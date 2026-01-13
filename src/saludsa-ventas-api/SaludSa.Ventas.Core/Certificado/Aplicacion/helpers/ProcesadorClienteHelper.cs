using System;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;

public class ProcesadorClienteHelper
{
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IPersonaRepositorio _personaRepositorio;

    public ProcesadorClienteHelper(
        IClienteRepositorio clienteRepositorio,
        IPersonaRepositorio personaRepositorio)
    {
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _personaRepositorio = personaRepositorio ?? throw new ArgumentNullException(nameof(personaRepositorio));
    }

    /// <summary>
    /// Procesa un cliente por tipo (contratante, titular o facturación)
    /// </summary>
    public async Task<Resultado<ClienteInfo>> ProcesarClienteAsync(
        ClientePersonaRequest? request,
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
        if (request.IdPersonas.HasValue && request.PersonaCompleta != null)
        {
            return Resultado<ClienteInfo>.Fallo(
                $"Para {tipo}, no puede enviar idPersonas y PersonaCompleta al mismo tiempo. Use uno u otro.");
        }

        // Validar que se envíe al menos uno
        if (!request.IdPersonas.HasValue && request.PersonaCompleta == null)
        {
            return Resultado<ClienteInfo>.Fallo(
                $"Para {tipo}, debe proporcionar idPersonas (cliente existente) o PersonaCompleta (cliente nuevo)");
        }

        // Caso 1: Cliente existente (solo se envía idPersonas)
        if (request.IdPersonas.HasValue && request.IdPersonas.Value != Guid.Empty)
        {
            return await ObtenerClienteExistentePorIdPersonaAsync(
                request.IdPersonas.Value,
                tipo,
                cancellationToken);
        }

        // Caso 2: Cliente nuevo (se envía PersonaCompleta)
        var personaRequest = request.PersonaCompleta!;

        // Validar que tenga número de identificación
        if (string.IsNullOrWhiteSpace(personaRequest.NumeroIdentificacion))
        {
            return Resultado<ClienteInfo>.Fallo(
                $"El número de identificación es requerido para crear el {tipo}");
        }

        // Buscar por cédula para ver si ya existe
        var personaExistente = await _personaRepositorio.ObtenerPorNumeroIdentificacionAsync(
            personaRequest.NumeroIdentificacion,
            cancellationToken);

        if (personaExistente != null && personaExistente.Activo)
        {
            if (personaExistente.IdCompania != idCompania)
            {
                return Resultado<ClienteInfo>.Fallo(
                    $"La persona del {tipo} no pertenece a la compañía especificada");
            }

            var cliente = await _clienteRepositorio.ObtenerPorIdPersonaAsync(
                personaExistente.IdPersonas, cancellationToken);

            return Resultado<ClienteInfo>.Exito(new ClienteInfo
            {
                IdCliente = cliente?.IdClientes ?? Guid.Empty,
                IdPersona = personaExistente.IdPersonas,
                ClienteCreado = false,
                EsActualizacion = false, // No se actualiza, solo se usa la existente
                PersonaExistente = personaExistente,
                Tipo = tipo
            });
        }

        // Cliente no existe, se creará nuevo
        return Resultado<ClienteInfo>.Exito(new ClienteInfo
        {
            IdCliente = Guid.Empty,
            IdPersona = Guid.Empty,
            ClienteCreado = true,
            EsActualizacion = false,
            PersonaExistente = null,
            Tipo = tipo
        });
    }

    /// <summary>
    /// Procesa una persona de facturación (solo persona, sin cliente)
    /// </summary>
    public async Task<Resultado<ClienteInfo>> ProcesarPersonaFacturacionAsync(
        PersonaFacturacionRequest? request,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        // Si no hay request, retornar error
        if (request == null)
        {
            return Resultado<ClienteInfo>.Fallo("La facturación es requerida");
        }

        // Validar que no se envíen ambos campos
        if (request.IdPersonas.HasValue && request.PersonaCompleta != null)
        {
            return Resultado<ClienteInfo>.Fallo(
                "Para facturación, no puede enviar idPersonas y PersonaCompleta al mismo tiempo. Use uno u otro.");
        }

        // Validar que se envíe al menos uno
        if (!request.IdPersonas.HasValue && request.PersonaCompleta == null)
        {
            return Resultado<ClienteInfo>.Fallo(
                "Para facturación, debe proporcionar idPersonas (persona existente) o PersonaCompleta (persona nueva)");
        }

        // Caso 1: Persona existente (solo se envía idPersonas)
        if (request.IdPersonas.HasValue && request.IdPersonas.Value != Guid.Empty)
        {
            var persona = await _personaRepositorio.ObtenerPorIdAsync(
                request.IdPersonas.Value, cancellationToken);

            if (persona == null || !persona.Activo)
            {
                return Resultado<ClienteInfo>.Fallo(
                    $"No se encontró la persona de facturación con ID {request.IdPersonas.Value}");
            }

            if (persona.IdCompania != idCompania)
            {
                return Resultado<ClienteInfo>.Fallo(
                    "La persona de facturación no pertenece a la compañía especificada");
            }

            return Resultado<ClienteInfo>.Exito(new ClienteInfo
            {
                IdCliente = Guid.Empty, // Facturación no tiene cliente
                IdPersona = persona.IdPersonas,
                ClienteCreado = false,
                EsActualizacion = false,
                PersonaExistente = persona,
                Tipo = TipoCliente.Facturacion
            });
        }

        // Caso 2: Persona nueva (se envía PersonaCompleta)
        var personaRequest = request.PersonaCompleta!;

        // Validar que tenga número de identificación
        if (string.IsNullOrWhiteSpace(personaRequest.NumeroIdentificacion))
        {
            return Resultado<ClienteInfo>.Fallo(
                "El número de identificación es requerido para crear la persona de facturación");
        }

        // Buscar por cédula para ver si ya existe
        var personaExistente = await _personaRepositorio.ObtenerPorNumeroIdentificacionAsync(
            personaRequest.NumeroIdentificacion,
            cancellationToken);

        if (personaExistente != null && personaExistente.Activo)
        {
            if (personaExistente.IdCompania != idCompania)
            {
                return Resultado<ClienteInfo>.Fallo(
                    "La persona de facturación no pertenece a la compañía especificada");
            }

            return Resultado<ClienteInfo>.Exito(new ClienteInfo
            {
                IdCliente = Guid.Empty,
                IdPersona = personaExistente.IdPersonas,
                ClienteCreado = false,
                EsActualizacion = false, // No se actualiza, solo se usa la existente
                PersonaExistente = personaExistente,
                Tipo = TipoCliente.Facturacion
            });
        }

        // Persona no existe, se creará nueva
        return Resultado<ClienteInfo>.Exito(new ClienteInfo
        {
            IdCliente = Guid.Empty,
            IdPersona = Guid.Empty,
            ClienteCreado = true,
            EsActualizacion = false,
            PersonaExistente = null,
            Tipo = TipoCliente.Facturacion
        });
    }

    private async Task<Resultado<ClienteInfo>> ObtenerClienteExistentePorIdPersonaAsync(
        Guid idPersona,
        TipoCliente tipo,
        CancellationToken cancellationToken)
    {
        var persona = await _personaRepositorio.ObtenerPorIdAsync(idPersona, cancellationToken);

        if (persona == null || !persona.Activo)
        {
            return Resultado<ClienteInfo>.Fallo(
                $"No se encontró la persona del {tipo} con ID {idPersona}");
        }

        // Para facturación, no necesita cliente
        if (tipo == TipoCliente.Facturacion)
        {
            return Resultado<ClienteInfo>.Exito(new ClienteInfo
            {
                IdCliente = Guid.Empty,
                IdPersona = idPersona,
                ClienteCreado = false,
                EsActualizacion = false,
                PersonaExistente = persona,
                Tipo = tipo
            });
        }

        // Para contratante y titular, buscar el cliente
        var cliente = await _clienteRepositorio.ObtenerPorIdPersonaAsync(idPersona, cancellationToken);

        if (cliente == null || !cliente.Activo)
        {
            return Resultado<ClienteInfo>.Fallo(
                $"No se encontró el cliente del {tipo} para la persona con ID {idPersona}");
        }

        return Resultado<ClienteInfo>.Exito(new ClienteInfo
        {
            IdCliente = cliente.IdClientes,
            IdPersona = idPersona,
            ClienteCreado = false,
            EsActualizacion = false,
            PersonaExistente = persona,
            Tipo = tipo
        });
    }
}