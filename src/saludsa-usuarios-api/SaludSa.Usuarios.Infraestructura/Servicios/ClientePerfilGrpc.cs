using Grpc.Net.Client;
using SaludSa.Perfil.Api.Grpc;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Infraestructura.Servicios;

/// <summary>
/// Cliente gRPC para el servicio de Perfiles
/// </summary>
public interface IClientePerfilGrpc
{
    /// <summary>
    /// Obtiene un perfil por su ID
    /// </summary>
    Task<PerfilRespuestaGrpc?> ObtenerPerfilPorIdAsync(Guid idPerfil, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifica si un perfil existe y está activo
    /// </summary>
    Task<(bool Existe, bool Activo)> VerificarPerfilAsync(Guid idPerfil, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el perfil activo de un usuario
    /// </summary>
    Task<PerfilRespuestaGrpc?> ObtenerPerfilActivoPorUsuarioAsync(Guid idUsuario, CancellationToken cancellationToken = default);

    /// <summary>
    /// Asigna un perfil a un usuario
    /// </summary>
    Task<AsignarPerfilAUsuarioRespuesta> AsignarPerfilAUsuarioAsync(Guid idUsuario, Guid idPerfil, Guid idCompania, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza el perfil asignado a un usuario
    /// </summary>
    Task<ActualizarPerfilUsuarioRespuesta> ActualizarPerfilUsuarioAsync(Guid idUsuario, Guid idPerfil, Guid idCompania, CancellationToken cancellationToken = default);
}

/// <summary>
/// Implementación del cliente gRPC para el servicio de Perfiles
/// </summary>
public class ClientePerfilGrpc : IClientePerfilGrpc
{
    private readonly PerfilGrpc.PerfilGrpcClient _client;
    private readonly ILogger<ClientePerfilGrpc> _logger;

    public ClientePerfilGrpc(
        PerfilGrpc.PerfilGrpcClient client,
        ILogger<ClientePerfilGrpc> logger)
    {
        _client = client;
        _logger = logger;
    }

    public async Task<PerfilRespuestaGrpc?> ObtenerPerfilPorIdAsync(
        Guid idPerfil,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Obteniendo perfil por ID vía gRPC: {IdPerfil}", idPerfil);
            }

            var request = new ObtenerPerfilPorIdSolicitud
            {
                IdPerfil = idPerfil.ToString()
            };

            var respuesta = await _client.ObtenerPorIdAsync(request, cancellationToken: cancellationToken);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                var codigoPerfil = respuesta.CodigoPerfil;
                _logger.LogInformation("Perfil obtenido exitosamente: {CodigoPerfil}", codigoPerfil);
            }

            return respuesta;
        }
        catch (Grpc.Core.RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.NotFound)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("Perfil no encontrado: {IdPerfil}", idPerfil);
            }
            return null;
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener perfil por ID vía gRPC: {IdPerfil}", idPerfil);
            }
            throw;
        }
    }

    public async Task<(bool Existe, bool Activo)> VerificarPerfilAsync(
        Guid idPerfil,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Verificando existencia de perfil vía gRPC: {IdPerfil}", idPerfil);
            }

            var request = new ExistePerfilSolicitud
            {
                IdPerfil = idPerfil.ToString()
            };

            var respuesta = await _client.ExisteYActivoAsync(request, cancellationToken: cancellationToken);

            return (respuesta.Existe, respuesta.Activo);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al verificar perfil vía gRPC: {IdPerfil}", idPerfil);
            }
            return (false, false);
        }
    }

    public async Task<PerfilRespuestaGrpc?> ObtenerPerfilActivoPorUsuarioAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Obteniendo perfil activo por usuario vía gRPC: {IdUsuario}", idUsuario);
            }

            var request = new ObtenerPerfilActivoPorUsuarioSolicitud
            {
                IdUsuario = idUsuario.ToString()
            };

            var respuesta = await _client.ObtenerPerfilActivoPorUsuarioAsync(request, cancellationToken: cancellationToken);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                var codigoPerfil = respuesta.CodigoPerfil;
                _logger.LogInformation("Perfil activo obtenido exitosamente: {CodigoPerfil}", codigoPerfil);
            }

            return respuesta;
        }
        catch (Grpc.Core.RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.NotFound)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("No se encontró perfil activo para usuario: {IdUsuario}", idUsuario);
            }
            return null;
        }
        catch (Grpc.Core.RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.Unimplemented)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "El método ObtenerPerfilActivoPorUsuario no está implementado en el servidor gRPC. Asegúrese de que el servicio de perfil esté corriendo y actualizado. Usuario: {IdUsuario}", idUsuario);
            }
            throw new InvalidOperationException("El método gRPC ObtenerPerfilActivoPorUsuario no está disponible en el servidor. Verifique que el servicio de perfil esté corriendo y actualizado.", ex);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener perfil activo por usuario vía gRPC: {IdUsuario}", idUsuario);
            }
            throw;
        }
    }

    public async Task<AsignarPerfilAUsuarioRespuesta> AsignarPerfilAUsuarioAsync(
        Guid idUsuario,
        Guid idPerfil,
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Asignando perfil {IdPerfil} al usuario {IdUsuario} vía gRPC", idPerfil, idUsuario);
            }

            var request = new AsignarPerfilAUsuarioSolicitud
            {
                IdUsuario = idUsuario.ToString(),
                IdPerfil = idPerfil.ToString(),
                IdCompania = idCompania.ToString()
            };

            var respuesta = await _client.AsignarPerfilAUsuarioAsync(request, cancellationToken: cancellationToken);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                var mensaje = respuesta.Mensaje;
                _logger.LogInformation("Perfil asignado exitosamente: {Mensaje}", mensaje);
            }

            return respuesta;
        }
        catch (Grpc.Core.RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.Unimplemented)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "El método AsignarPerfilAUsuario no está implementado en el servidor gRPC. Asegúrese de que el servicio de perfil esté corriendo y actualizado.");
            }
            throw new InvalidOperationException("El método gRPC AsignarPerfilAUsuario no está disponible en el servidor. Verifique que el servicio de perfil esté corriendo y actualizado.", ex);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al asignar perfil a usuario vía gRPC: {IdUsuario}, {IdPerfil}", idUsuario, idPerfil);
            }
            throw;
        }
    }

    public async Task<ActualizarPerfilUsuarioRespuesta> ActualizarPerfilUsuarioAsync(
        Guid idUsuario,
        Guid idPerfil,
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Actualizando perfil {IdPerfil} del usuario {IdUsuario} vía gRPC", idPerfil, idUsuario);
            }

            var request = new ActualizarPerfilUsuarioSolicitud
            {
                IdUsuario = idUsuario.ToString(),
                IdPerfil = idPerfil.ToString(),
                IdCompania = idCompania.ToString()
            };

            var respuesta = await _client.ActualizarPerfilUsuarioAsync(request, cancellationToken: cancellationToken);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                var mensaje = respuesta.Mensaje;
                _logger.LogInformation("Perfil actualizado exitosamente: {Mensaje}", mensaje);
            }

            return respuesta;
        }
        catch (Grpc.Core.RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.Unimplemented)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "El método ActualizarPerfilUsuario no está implementado en el servidor gRPC. Asegúrese de que el servicio de perfil esté corriendo y actualizado.");
            }
            throw new InvalidOperationException("El método gRPC ActualizarPerfilUsuario no está disponible en el servidor. Verifique que el servicio de perfil esté corriendo y actualizado.", ex);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al actualizar perfil de usuario vía gRPC: {IdUsuario}, {IdPerfil}", idUsuario, idPerfil);
            }
            throw;
        }
    }
}

