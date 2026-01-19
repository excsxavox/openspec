using Grpc.Core;
using Microsoft.Extensions.Logging;
using SaludSa.Digitalizacion.Core.Puertos.Salida;
using SaludSa.Perfil.Api.Grpc;
using SaludSa.Usuarios.Api.Grpc;

namespace SaludSa.Digitalizacion.Infraestructura.Servicios;

/// <summary>
/// Cliente gRPC para consultar información de usuarios y perfiles
/// </summary>
public class ClienteGrpcUsuario : IServicioUsuarioExterno
{
    private readonly UsuariosGrpc.UsuariosGrpcClient _clienteUsuarios;
    private readonly PerfilGrpc.PerfilGrpcClient _clientePerfil;
    private readonly ILogger<ClienteGrpcUsuario> _logger;

    public ClienteGrpcUsuario(
        UsuariosGrpc.UsuariosGrpcClient clienteUsuarios,
        PerfilGrpc.PerfilGrpcClient clientePerfil,
        ILogger<ClienteGrpcUsuario> logger)
    {
        _clienteUsuarios = clienteUsuarios;
        _clientePerfil = clientePerfil;
        _logger = logger;
    }

    public async Task<Guid?> ObtenerIdSponsorAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // TODO: Implementar consulta al servicio de usuarios para obtener Sponsor
            // Por ahora retornamos null, esto debe consultarse desde el servicio de usuarios
            // que tiene la información de jerarquía (ZonaJerarquiaDto)
            _logger.LogWarning("ObtenerIdSponsorAsync no implementado completamente para usuario {IdUsuario}", idUsuario);
            return null;
        }
        catch (RpcException ex)
        {
            _logger.LogError(ex, "Error gRPC al obtener Sponsor del usuario {IdUsuario}", idUsuario);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener Sponsor del usuario {IdUsuario}", idUsuario);
            return null;
        }
    }

    public async Task<Guid?> ObtenerIdAgenciaAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // TODO: Implementar consulta al servicio de usuarios para obtener Agencia
            // Por ahora retornamos null, esto debe consultarse desde el servicio de usuarios
            // que tiene la información de jerarquía (LugarJerarquiaDto)
            _logger.LogWarning("ObtenerIdAgenciaAsync no implementado completamente para usuario {IdUsuario}", idUsuario);
            return null;
        }
        catch (RpcException ex)
        {
            _logger.LogError(ex, "Error gRPC al obtener Agencia del usuario {IdUsuario}", idUsuario);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener Agencia del usuario {IdUsuario}", idUsuario);
            return null;
        }
    }

    public async Task<string?> ObtenerNombrePerfilAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerPerfilActivoPorUsuarioSolicitud
            {
                IdUsuario = idUsuario.ToString()
            };

            var response = await _clientePerfil.ObtenerPerfilActivoPorUsuarioAsync(
                request,
                cancellationToken: cancellationToken);

            return response?.NombrePerfil;
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            _logger.LogInformation("Usuario {IdUsuario} no tiene perfil asignado", idUsuario);
            return null;
        }
        catch (RpcException ex)
        {
            _logger.LogError(ex, "Error gRPC al obtener perfil del usuario {IdUsuario}", idUsuario);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener perfil del usuario {IdUsuario}", idUsuario);
            return null;
        }
    }
}
