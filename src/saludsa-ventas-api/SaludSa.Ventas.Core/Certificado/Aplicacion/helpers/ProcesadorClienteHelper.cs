// SaludSa.Ventas.Core/Certificado/Aplicacion/Ventas/Helpers/ProcesadorClienteHelper.cs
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

    public async Task<Resultado<ClienteInfo>> ProcesarClienteAsync(
        CrearVentaConClienteRequest request,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        // Caso 1: Cliente existente por ID
        if (request.IdClienteTipoContratanteExistente.HasValue)
        {
            return await ObtenerClienteExistentePorIdAsync(
                request.IdClienteTipoContratanteExistente.Value,
                cancellationToken);
        }

        // Caso 2: Cliente nuevo o existente por cédula
        if (request.ClienteNuevo == null)
        {
            return Resultado<ClienteInfo>.Fallo(
                "Debe proporcionar datos de cliente nuevo o ID de cliente existente");
        }

        if (string.IsNullOrWhiteSpace(request.ClienteNuevo.NumeroIdentificacion))
        {
            return Resultado<ClienteInfo>.Fallo(
                "El número de identificación es requerido para crear o buscar un cliente");
        }

        // Buscar por cédula
        var personaExistente = await _personaRepositorio.ObtenerPorNumeroIdentificacionAsync(
            request.ClienteNuevo.NumeroIdentificacion,
            cancellationToken);

        if (personaExistente != null && personaExistente.Activo)
        {
            if (personaExistente.IdCompania != idCompania)
            {
                return Resultado<ClienteInfo>.Fallo(
                    "La persona no pertenece a la compañía especificada");
            }

            var cliente = await _clienteRepositorio.ObtenerPorIdPersonaAsync(
                personaExistente.IdPersonas, cancellationToken);

            return Resultado<ClienteInfo>.Exito(new ClienteInfo
            {
                IdCliente = cliente?.IdClientes ?? Guid.Empty,
                IdPersona = personaExistente.IdPersonas,
                ClienteCreado = false,
                EsActualizacion = true,
                PersonaExistente = personaExistente
            });
        }

        // Cliente no existe
        return Resultado<ClienteInfo>.Exito(new ClienteInfo
        {
            IdCliente = Guid.Empty,
            IdPersona = Guid.Empty,
            ClienteCreado = true,
            EsActualizacion = false,
            PersonaExistente = null
        });
    }

    private async Task<Resultado<ClienteInfo>> ObtenerClienteExistentePorIdAsync(
        Guid idCliente,
        CancellationToken cancellationToken)
    {
        var cliente = await _clienteRepositorio.ObtenerPorIdAsync(idCliente, cancellationToken);

        if (cliente == null || !cliente.Activo)
        {
            return Resultado<ClienteInfo>.Fallo(
                $"No se encontró el cliente con ID {idCliente}");
        }

        return Resultado<ClienteInfo>.Exito(new ClienteInfo
        {
            IdCliente = idCliente,
            IdPersona = cliente.IdPersonas,
            ClienteCreado = false,
            EsActualizacion = false,
            PersonaExistente = null
        });
    }
}
