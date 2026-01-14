using System;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;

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

        // Validar que tenga número de identificación
        if (string.IsNullOrWhiteSpace(intervinienteRequest.NumeroIdentificacion))
        {
            return Resultado<ClienteInfo>.Fallo(
                $"El número de identificación es requerido para crear el {tipo}");
        }

        // Buscar por cédula para ver si ya existe
        var intervinienteExistente = await _intervinienteRepositorio.ObtenerPorNumeroIdentificacionAsync(
            intervinienteRequest.NumeroIdentificacion,
            cancellationToken);

        if (intervinienteExistente != null && intervinienteExistente.Activo)
        {
            if (intervinienteExistente.IdCompania != idCompania)
            {
                return Resultado<ClienteInfo>.Fallo(
                    $"El interviniente del {tipo} no pertenece a la compañía especificada");
            }

            var cliente = await _clienteRepositorio.ObtenerPorIdIntervinienteAsync(
                intervinienteExistente.IdIntervinientes, cancellationToken);

            return Resultado<ClienteInfo>.Exito(new ClienteInfo
            {
                IdCliente = cliente?.IdClientes ?? Guid.Empty,
                IdInterviniente = intervinienteExistente.IdIntervinientes,
                ClienteCreado = false,
                EsActualizacion = false, // No se actualiza, solo se usa el existente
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
        // Si no hay request, retornar error
        if (request == null)
        {
            return Resultado<ClienteInfo>.Fallo("La facturación es requerida");
        }

        // Validar que no se envíen ambos campos
        if (request.IdIntervinientes.HasValue && request.IntervinienteCompleto != null)
        {
            return Resultado<ClienteInfo>.Fallo(
                "Para facturación, no puede enviar idIntervinientes y IntervinienteCompleto al mismo tiempo. Use uno u otro.");
        }

        // Validar que se envíe al menos uno
        if (!request.IdIntervinientes.HasValue && request.IntervinienteCompleto == null)
        {
            return Resultado<ClienteInfo>.Fallo(
                "Para facturación, debe proporcionar idIntervinientes (interviniente existente) o IntervinienteCompleto (interviniente nuevo)");
        }

        // Caso 1: Interviniente existente (solo se envía idIntervinientes)
        if (request.IdIntervinientes.HasValue && request.IdIntervinientes.Value != Guid.Empty)
        {
            var interviniente = await _intervinienteRepositorio.ObtenerPorIdAsync(
                request.IdIntervinientes.Value, cancellationToken);

            if (interviniente == null || !interviniente.Activo)
            {
                return Resultado<ClienteInfo>.Fallo(
                    $"No se encontró el interviniente de facturación con ID {request.IdIntervinientes.Value}");
            }

            if (interviniente.IdCompania != idCompania)
            {
                return Resultado<ClienteInfo>.Fallo(
                    "El interviniente de facturación no pertenece a la compañía especificada");
            }

            return Resultado<ClienteInfo>.Exito(new ClienteInfo
            {
                IdCliente = Guid.Empty, // Facturación no tiene cliente
                IdInterviniente = interviniente.IdIntervinientes,
                ClienteCreado = false,
                EsActualizacion = false,
                IntervinienteExistente = interviniente,
                Tipo = TipoCliente.Facturacion
            });
        }

        // Caso 2: Interviniente nuevo (se envía IntervinienteCompleto)
        var intervinienteRequest = request.IntervinienteCompleto!;

        // Validar que tenga número de identificación
        if (string.IsNullOrWhiteSpace(intervinienteRequest.NumeroIdentificacion))
        {
            return Resultado<ClienteInfo>.Fallo(
                "El número de identificación es requerido para crear el interviniente de facturación");
        }

        // Buscar por cédula para ver si ya existe
        var intervinienteExistente = await _intervinienteRepositorio.ObtenerPorNumeroIdentificacionAsync(
            intervinienteRequest.NumeroIdentificacion,
            cancellationToken);

        if (intervinienteExistente != null && intervinienteExistente.Activo)
        {
            if (intervinienteExistente.IdCompania != idCompania)
            {
                return Resultado<ClienteInfo>.Fallo(
                    "El interviniente de facturación no pertenece a la compañía especificada");
            }

            return Resultado<ClienteInfo>.Exito(new ClienteInfo
            {
                IdCliente = Guid.Empty,
                IdInterviniente = intervinienteExistente.IdIntervinientes,
                ClienteCreado = false,
                EsActualizacion = false, // No se actualiza, solo se usa el existente
                IntervinienteExistente = intervinienteExistente,
                Tipo = TipoCliente.Facturacion
            });
        }

        // Interviniente no existe, se creará nuevo
        return Resultado<ClienteInfo>.Exito(new ClienteInfo
        {
            IdCliente = Guid.Empty,
            IdInterviniente = Guid.Empty,
            ClienteCreado = true,
            EsActualizacion = false,
            IntervinienteExistente = null,
            Tipo = TipoCliente.Facturacion
        });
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