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

    /// <summary>
    /// Obtiene todos los perfiles activos por compañía
    /// </summary>
    Task<ListaPerfilesRespuesta> ObtenerPerfilesPorCompaniaAsync(Guid? idCompania, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Obtiene los IDs de usuarios que tienen ALGUNO de los perfiles especificados
    /// IMPORTANTE: idCompania es OBLIGATORIO para filtrar tabla Perfil y tabla PerfilUsuario
    /// </summary>
    Task<List<Guid>> ObtenerUsuariosPorPerfilesAsync(
        List<Guid> idPerfiles,
        Guid idCompania,  // MANDATORY
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Obtiene perfiles activos para múltiples usuarios en una sola llamada (batch)
    /// IMPORTANTE: idCompania es OBLIGATORIO para filtrar tabla PerfilUsuario por compañía
    /// </summary>
    Task<Dictionary<Guid, PerfilRespuestaGrpc?>> ObtenerPerfilesActivosPorUsuariosAsync(
        List<Guid> idsUsuarios,
        Guid idCompania,  // MANDATORY
        CancellationToken cancellationToken = default);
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
            var request = new ObtenerPerfilPorIdSolicitud
            {
                IdPerfil = idPerfil.ToString()
            };

            var respuesta = await _client.ObtenerPorIdAsync(request, cancellationToken: cancellationToken);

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
            var request = new ObtenerPerfilActivoPorUsuarioSolicitud
            {
                IdUsuario = idUsuario.ToString()
            };

            var respuesta = await _client.ObtenerPerfilActivoPorUsuarioAsync(request, cancellationToken: cancellationToken);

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
            var idUsuarioLog = idUsuario;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "El método ObtenerPerfilActivoPorUsuario no está implementado en el servidor gRPC. Asegúrese de que el servicio de perfil esté corriendo y actualizado. Usuario: {IdUsuario}", idUsuarioLog);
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
            var request = new AsignarPerfilAUsuarioSolicitud
            {
                IdUsuario = idUsuario.ToString(),
                IdPerfil = idPerfil.ToString(),
                IdCompania = idCompania.ToString()
            };

            var respuesta = await _client.AsignarPerfilAUsuarioAsync(request, cancellationToken: cancellationToken);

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
            var request = new ActualizarPerfilUsuarioSolicitud
            {
                IdUsuario = idUsuario.ToString(),
                IdPerfil = idPerfil.ToString(),
                IdCompania = idCompania.ToString()
            };

            var respuesta = await _client.ActualizarPerfilUsuarioAsync(request, cancellationToken: cancellationToken);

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

    public async Task<ListaPerfilesRespuesta> ObtenerPerfilesPorCompaniaAsync(
        Guid? idCompania,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerPerfilesPorCompaniaSolicitud
            {
                IdCompania = idCompania?.ToString() ?? string.Empty
            };

            var respuesta = await _client.ObtenerPerfilesPorCompaniaAsync(request, cancellationToken: cancellationToken);

            return respuesta;
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener perfiles por compañía vía gRPC: {IdCompania}", idCompania);
            }
            throw;
        }
    }

    public async Task<List<Guid>> ObtenerUsuariosPorPerfilesAsync(
        List<Guid> idPerfiles,
        Guid idCompania,  // CHANGED: Now MANDATORY
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (idPerfiles == null || !idPerfiles.Any())
            {
                _logger.LogWarning("ObtenerUsuariosPorPerfiles llamado sin IDs de perfiles");
                return new List<Guid>();
            }
            
            var request = new ObtenerUsuariosPorPerfilesSolicitud
            {
                IdCompania = idCompania.ToString(),  // MANDATORY - not empty
                SoloActivos = true
            };
            request.IdPerfiles.AddRange(idPerfiles.Select(id => id.ToString()));
            
            if (_logger.IsEnabled(LogLevel.Information))
            {
                var perfilesStr = string.Join(", ", idPerfiles);
                _logger.LogInformation(
                    "Llamando Perfil API: Filtrando usuarios por perfiles en compañía {IdCompania}. Perfiles: {Perfiles}", 
                    idCompania, perfilesStr);
            }
            
            var respuesta = await _client.ObtenerUsuariosPorPerfilesAsync(
                request, 
                cancellationToken: cancellationToken);
            
            var userIds = respuesta.IdUsuarios
                .Where(id => Guid.TryParse(id, out _))
                .Select(id => Guid.Parse(id))
                .ToList();
            
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Perfil API retornó {Count} usuarios con perfiles en compañía {IdCompania}", 
                    userIds.Count, idCompania);
            }
            
            return userIds;
        }
        catch (Grpc.Core.RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.Unavailable)
        {
            _logger.LogError(ex, 
                "Error gRPC (Unavailable) al obtener usuarios por perfiles en compañía {IdCompania}: {Error}", 
                idCompania,
                ex.Status.Detail);
            return new List<Guid>();
        }
        catch (Grpc.Core.RpcException ex)
        {
            _logger.LogError(ex, 
                "Error gRPC al obtener usuarios por perfiles en compañía {IdCompania}: {Error}", 
                idCompania,
                ex.Status.Detail);
            return new List<Guid>();
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, 
                    "Error al obtener usuarios por perfiles vía gRPC");
            }
            // Return empty list on error (graceful degradation)
            return new List<Guid>();
        }
    }

    public async Task<Dictionary<Guid, PerfilRespuestaGrpc?>> ObtenerPerfilesActivosPorUsuariosAsync(
        List<Guid> idsUsuarios,
        Guid idCompania,  // CHANGED: Now MANDATORY
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (!idsUsuarios.Any())
            {
                return new Dictionary<Guid, PerfilRespuestaGrpc?>();
            }
            
            var request = new ObtenerPerfilesActivosPorUsuariosSolicitud
            {
                IdCompania = idCompania.ToString()  // MANDATORY - filters PerfilUsuario table
            };
            request.IdUsuarios.AddRange(idsUsuarios.Select(id => id.ToString()));
            
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Llamando Perfil API: Obteniendo perfiles para {Count} usuarios en compañía {IdCompania}",
                    idsUsuarios.Count, idCompania);
            }
            
            var respuesta = await _client.ObtenerPerfilesActivosPorUsuariosAsync(
                request, 
                cancellationToken: cancellationToken);
            
            var resultado = new Dictionary<Guid, PerfilRespuestaGrpc?>();
            
            foreach (var kvp in respuesta.PerfilesPorUsuario)
            {
                if (!Guid.TryParse(kvp.Key, out var userId))
                    continue;
                
                if (kvp.Value.TienePerfil)
                {
                    // Convert PerfilActivoInfo to PerfilRespuestaGrpc
                    resultado[userId] = new PerfilRespuestaGrpc
                    {
                        IdPerfil = kvp.Value.IdPerfil,
                        CodigoPerfil = kvp.Value.CodigoPerfil,
                        NombrePerfil = kvp.Value.NombrePerfil,
                        DescripcionPerfil = string.Empty,
                        IdCompania = idCompania.ToString(),
                        Activo = true
                    };
                }
                else
                {
                    resultado[userId] = null;
                }
            }
            
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Perfil API retornó perfiles para {Count} usuarios en compañía {IdCompania}", 
                    resultado.Count, idCompania);
            }
            
            return resultado;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Error al obtener perfiles activos por usuarios en compañía {IdCompania} vía gRPC: {Error}", 
                idCompania,
                ex.Message);
            return new Dictionary<Guid, PerfilRespuestaGrpc?>();
        }
    }
}

