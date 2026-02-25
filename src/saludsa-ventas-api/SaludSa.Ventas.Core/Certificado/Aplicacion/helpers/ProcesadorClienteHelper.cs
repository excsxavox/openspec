using System;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

public class ProcesadorClienteHelper
{
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;

    public ProcesadorClienteHelper(
        IClienteRepositorio clienteRepositorio,
        IIntervinienteRepositorio intervinienteRepositorio)
    {
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
    }

    /// <summary>
    /// Procesa un cliente por tipo (contratante, titular o facturación)
    /// </summary>
    public async Task<Resultado<ClienteInfo>> ProcesarClienteAsync(
        ClienteIntervinienteRequest? request,
        TipoCliente tipo,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        // Si no hay request, retornar error
        if (request == null)
        {
            return Resultado<ClienteInfo>.Fallo(
                $"El {tipo} es requerido");
        }

        // Validar que no se envíen ambos campos
        if (request.IdIntervinientes.HasValue && request.IntervinienteCompleto != null)
        {
            return Resultado<ClienteInfo>.Fallo(
                $"Para {tipo}, no puede enviar idIntervinientes y IntervinienteCompleto al mismo tiempo. Use uno u otro.");
        }

        // Validar que se envíe al menos uno
        if (!request.IdIntervinientes.HasValue && request.IntervinienteCompleto == null)
        {
            return Resultado<ClienteInfo>.Fallo(
                $"Para {tipo}, debe proporcionar idIntervinientes (cliente existente) o IntervinienteCompleto (cliente nuevo)");
        }

        // Caso 1: Cliente existente (solo se envía idIntervinientes)
        if (request.IdIntervinientes.HasValue && request.IdIntervinientes.Value != Guid.Empty)
        {
            return await ObtenerClienteExistentePorIdIntervinienteAsync(
                request.IdIntervinientes.Value,
                tipo,
                cancellationToken);
        }

        // Caso 2: Cliente nuevo (se envía IntervinienteCompleto)
        var intervinienteRequest = request.IntervinienteCompleto!;

        // Priorizar siempre el IdCompania que viene en el request sobre el del token
        // Si el request tiene un IdCompania válido (no Guid.Empty), usarlo; sino usar el del token
        var idCompaniaParaValidar = intervinienteRequest.IdCompania != Guid.Empty 
            ? intervinienteRequest.IdCompania 
            : idCompania;

        // Buscar por cédula para ver si ya existe (solo si se proporciona número de identificación)
        Interviniente? intervinienteExistente = null;
        if (!string.IsNullOrWhiteSpace(intervinienteRequest.NumeroIdentificacion))
        {
            intervinienteExistente = await _intervinienteRepositorio.ObtenerPorNumeroIdentificacionAsync(
                intervinienteRequest.NumeroIdentificacion,
                cancellationToken);
        }

        if (intervinienteExistente != null && intervinienteExistente.Activo)
        {
            // Validar que el interviniente existente pertenezca a la compañía especificada en el request
            if (intervinienteExistente.IdCompania != idCompaniaParaValidar)
            {
                // Si se permite, crear nuevo interviniente en la compañía actual (venta monitoreada)
                if (request.PermitirIntervinienteOtraCompania)
                {
                    return Resultado<ClienteInfo>.Exito(new ClienteInfo
                    {
                        IdCliente = Guid.Empty,
                        IdInterviniente = Guid.Empty,
                        ClienteCreado = true,
                        EsActualizacion = false,
                        IntervinienteExistente = null,
                        Tipo = tipo
                    });
                }

                return Resultado<ClienteInfo>.Fallo(
                    $"El interviniente del {tipo} con número de identificación '{intervinienteRequest.NumeroIdentificacion}' " +
                    $"ya existe pero pertenece a otra compañía ");
            }

            var cliente = await _clienteRepositorio.ObtenerPorIdIntervinienteAsync(
                intervinienteExistente.IdIntervinientes, cancellationToken);

            // Si el interviniente existe pero no tiene cliente asociado, se debe crear el cliente
            bool necesitaCrearCliente = cliente == null || !cliente.Activo;

            return Resultado<ClienteInfo>.Exito(new ClienteInfo
            {
                IdCliente = cliente?.IdClientes ?? Guid.Empty,
                IdInterviniente = intervinienteExistente.IdIntervinientes,
                ClienteCreado = necesitaCrearCliente, // true si no existe cliente o está inactivo
                EsActualizacion = false,
                IntervinienteExistente = intervinienteExistente,
                Tipo = tipo
            });
        }

        // Cliente no existe, se creará nuevo
        return Resultado<ClienteInfo>.Exito(new ClienteInfo
        {
            IdCliente = Guid.Empty,
            IdInterviniente = Guid.Empty,
            ClienteCreado = true,
            EsActualizacion = false,
            IntervinienteExistente = null,
            Tipo = tipo
        });
    }

    /// <summary>
    /// Procesa un interviniente de facturación (solo interviniente, sin cliente)
    /// (Renombrado de Persona para mejor entendimiento de negocio)
    /// </summary>
    public async Task<Resultado<ClienteInfo>> ProcesarIntervinienteFacturacionAsync(
        IntervinienteFacturacionRequest? request,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        var validacion = ValidarRequestFacturacion(request);
        if (validacion != null)
        {
            return validacion;
        }

        if (request!.IdIntervinientes.HasValue && request.IdIntervinientes.Value != Guid.Empty)
        {
            return await ProcesarIntervinienteExistenteFacturacionAsync(
                request.IdIntervinientes.Value, idCompania, cancellationToken);
        }

        return await ProcesarIntervinienteNuevoFacturacionAsync(
            request.IntervinienteCompleto!, idCompania, cancellationToken);
    }

    private static Resultado<ClienteInfo>? ValidarRequestFacturacion(IntervinienteFacturacionRequest? request)
    {
        if (request == null)
        {
            return Resultado<ClienteInfo>.Fallo("La facturación es requerida");
        }

        if (request.IdIntervinientes.HasValue && request.IntervinienteCompleto != null)
        {
            return Resultado<ClienteInfo>.Fallo(
                "Para facturación, no puede enviar idIntervinientes y IntervinienteCompleto al mismo tiempo. Use uno u otro.");
        }

        if (!request.IdIntervinientes.HasValue && request.IntervinienteCompleto == null)
        {
            return Resultado<ClienteInfo>.Fallo(
                "Para facturación, debe proporcionar idIntervinientes (interviniente existente) o IntervinienteCompleto (interviniente nuevo)");
        }

        return null;
    }

    private async Task<Resultado<ClienteInfo>> ProcesarIntervinienteExistenteFacturacionAsync(
        Guid idInterviniente,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        var interviniente = await _intervinienteRepositorio.ObtenerPorIdAsync(
            idInterviniente, cancellationToken);

        if (interviniente == null || !interviniente.Activo)
        {
            return Resultado<ClienteInfo>.Fallo(
                $"No se encontró el interviniente de facturación con ID {idInterviniente}");
        }

        if (interviniente.IdCompania != idCompania)
        {
            return Resultado<ClienteInfo>.Fallo(
                "El interviniente de facturación no pertenece a la compañía especificada");
        }

        return Resultado<ClienteInfo>.Exito(CrearClienteInfoFacturacion(interviniente, false));
    }

    private async Task<Resultado<ClienteInfo>> ProcesarIntervinienteNuevoFacturacionAsync(
        GuardarIntervinienteCompletaRequest intervinienteRequest,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        // Usar el IdCompania del intervinienteRequest si está presente, sino usar el del parámetro (del token)
        var idCompaniaParaValidar = intervinienteRequest.IdCompania != Guid.Empty 
            ? intervinienteRequest.IdCompania 
            : idCompania;

        var intervinienteExistente = await BuscarIntervinientePorIdentificacionAsync(
            intervinienteRequest.NumeroIdentificacion, cancellationToken);

        if (intervinienteExistente != null && intervinienteExistente.Activo)
        {
            if (intervinienteExistente.IdCompania != idCompaniaParaValidar)
            {
                return Resultado<ClienteInfo>.Fallo(
                    "El interviniente de facturación no pertenece a la compañía especificada");
            }

            return Resultado<ClienteInfo>.Exito(CrearClienteInfoFacturacion(intervinienteExistente, false));
        }

        return Resultado<ClienteInfo>.Exito(CrearClienteInfoFacturacion(null, true));
    }

    private async Task<Interviniente?> BuscarIntervinientePorIdentificacionAsync(
        string? numeroIdentificacion,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(numeroIdentificacion))
        {
            return null;
        }

        return await _intervinienteRepositorio.ObtenerPorNumeroIdentificacionAsync(
            numeroIdentificacion, cancellationToken);
    }

    private static ClienteInfo CrearClienteInfoFacturacion(Interviniente? interviniente, bool clienteCreado)
    {
        return new ClienteInfo
        {
            IdCliente = Guid.Empty,
            IdInterviniente = interviniente?.IdIntervinientes ?? Guid.Empty,
            ClienteCreado = clienteCreado,
            EsActualizacion = false,
            IntervinienteExistente = interviniente,
            Tipo = TipoCliente.Facturacion
        };
    }

    private async Task<Resultado<ClienteInfo>> ObtenerClienteExistentePorIdIntervinienteAsync(
        Guid idInterviniente,
        TipoCliente tipo,
        CancellationToken cancellationToken)
    {
        var interviniente = await _intervinienteRepositorio.ObtenerPorIdAsync(idInterviniente, cancellationToken);

        if (interviniente == null || !interviniente.Activo)
        {
            return Resultado<ClienteInfo>.Fallo(
                $"No se encontró el interviniente del {tipo} con ID {idInterviniente}");
        }

        // Para facturación, no necesita cliente
        if (tipo == TipoCliente.Facturacion)
        {
            return Resultado<ClienteInfo>.Exito(new ClienteInfo
            {
                IdCliente = Guid.Empty,
                IdInterviniente = idInterviniente,
                ClienteCreado = false,
                EsActualizacion = false,
                IntervinienteExistente = interviniente,
                Tipo = tipo
            });
        }

        // Para contratante y titular, buscar el cliente
        var cliente = await _clienteRepositorio.ObtenerPorIdIntervinienteAsync(idInterviniente, cancellationToken);

        if (cliente == null || !cliente.Activo)
        {
            return Resultado<ClienteInfo>.Fallo(
                $"No se encontró el cliente del {tipo} para el interviniente con ID {idInterviniente}");
        }

        return Resultado<ClienteInfo>.Exito(new ClienteInfo
        {
            IdCliente = cliente.IdClientes,
            IdInterviniente = idInterviniente,
            ClienteCreado = false,
            EsActualizacion = false,
            IntervinienteExistente = interviniente,
            Tipo = tipo
        });
    }
}