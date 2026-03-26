using Grpc.Net.Client;
using SaludSa.Perfil.Api.Grpc;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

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
    /// Obtiene los IDs de usuarios que tienen un perfil con un ComponenteUI cuyo CodigoComponente coincide.
    /// </summary>
    /// <param name="idCompania">ID de compañía (obligatorio)</param>
    /// <param name="codigoComponenteUI">Código del componente UI (ej: USUARIOS, VENTAS)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de IDs de usuarios</returns>
    Task<List<Guid>> ObtenerUsuariosPorCodigoComponenteUIAsync(
        Guid idCompania,
        string codigoComponenteUI,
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
    private readonly ILoggerPort _loggerEventGrid;

    public ClientePerfilGrpc(
        PerfilGrpc.PerfilGrpcClient client,
        ILoggerPort loggerEventGrid)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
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
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener perfil por ID vía gRPC", ex);
            throw new ErrorOperacionException("Error al obtener perfil por ID vía gRPC", ex);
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
            _loggerEventGrid.Error("Error al verificar perfil vía gRPC", ex);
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
            return null;
        }
        catch (Grpc.Core.RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.Unimplemented)
        {
            _loggerEventGrid.Error("El método gRPC ObtenerPerfilActivoPorUsuario no está disponible en el servidor", ex);
            throw new InvalidOperationException("El método gRPC ObtenerPerfilActivoPorUsuario no está disponible en el servidor. Verifique que el servicio de perfil esté corriendo y actualizado.", ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener perfil activo por usuario vía gRPC", ex);
            throw new ErrorOperacionException("Error al obtener perfil activo por usuario vía gRPC", ex);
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
            _loggerEventGrid.Error("El método gRPC AsignarPerfilAUsuario no está disponible en el servidor", ex);
            throw new InvalidOperationException("El método gRPC AsignarPerfilAUsuario no está disponible en el servidor. Verifique que el servicio de perfil esté corriendo y actualizado.", ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al asignar perfil a usuario vía gRPC", ex);
            throw new ErrorOperacionException("Error al asignar perfil a usuario vía gRPC", ex);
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
            _loggerEventGrid.Error("El método gRPC ActualizarPerfilUsuario no está disponible en el servidor", ex);
            throw new InvalidOperationException("El método gRPC ActualizarPerfilUsuario no está disponible en el servidor. Verifique que el servicio de perfil esté corriendo y actualizado.", ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al actualizar perfil de usuario vía gRPC", ex);
            throw new ErrorOperacionException("Error al actualizar perfil de usuario vía gRPC", ex);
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
            _loggerEventGrid.Error("Error al obtener perfiles por compañía vía gRPC", ex);
            throw new ErrorOperacionException("Error al obtener perfiles por compañía vía gRPC", ex);
        }
    }

    public async Task<List<Guid>> ObtenerUsuariosPorPerfilesAsync(
        List<Guid> idPerfiles,
        Guid idCompania,  // CHANGED: Now MANDATORY
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (idPerfiles == null || idPerfiles.Count == 0)
            {
                return new List<Guid>();
            }
            
            var request = new ObtenerUsuariosPorPerfilesSolicitud
            {
                IdCompania = idCompania.ToString(),  // MANDATORY - not empty
                SoloActivos = true
            };
            request.IdPerfiles.AddRange(idPerfiles.Select(id => id.ToString()));
            
            var respuesta = await _client.ObtenerUsuariosPorPerfilesAsync(
                request, 
                cancellationToken: cancellationToken);
            
            var userIds = respuesta.IdUsuarios
                .Where(id => Guid.TryParse(id, out _))
                .Select(id => Guid.Parse(id))
                .ToList();
            
            return userIds;
        }
        catch (Grpc.Core.RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.Unavailable)
        {
            _loggerEventGrid.Error("Error gRPC (Unavailable) al obtener usuarios por perfiles", ex);
            return new List<Guid>();
        }
        catch (Grpc.Core.RpcException ex)
        {
            _loggerEventGrid.Error("Error gRPC al obtener usuarios por perfiles", ex);
            return new List<Guid>();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener usuarios por perfiles vía gRPC", ex);
            return new List<Guid>();
        }
    }

    /// <summary>
    /// Obtiene los IDs de usuarios que tienen un perfil con el ComponenteUI indicado por código.
    /// </summary>
    public async Task<List<Guid>> ObtenerUsuariosPorCodigoComponenteUIAsync(
        Guid idCompania,
        string codigoComponenteUI,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(codigoComponenteUI))
            {
                return new List<Guid>();
            }

            var request = new ObtenerUsuariosPorCodigoComponenteUISolicitud
            {
                IdCompania = idCompania.ToString(),
                CodigoComponenteUi = codigoComponenteUI.Trim()
            };

            var respuesta = await _client.ObtenerUsuariosPorCodigoComponenteUIAsync(
                request,
                cancellationToken: cancellationToken);

            return respuesta.IdUsuarios
                .Where(id => Guid.TryParse(id, out _))
                .Select(id => Guid.Parse(id))
                .ToList();
        }
        catch (Grpc.Core.RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.Unavailable)
        {
            _loggerEventGrid.Error("Error gRPC (Unavailable) al obtener usuarios por código componente UI", ex);
            return new List<Guid>();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener usuarios por código componente UI vía gRPC", ex);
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
            if (idsUsuarios.Count == 0)
            {
                return new Dictionary<Guid, PerfilRespuestaGrpc?>();
            }
            
            var request = new ObtenerPerfilesActivosPorUsuariosSolicitud
            {
                IdCompania = idCompania.ToString()  // MANDATORY - filters PerfilUsuario table
            };
            request.IdUsuarios.AddRange(idsUsuarios.Select(id => id.ToString()));
            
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
            
            return resultado;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener perfiles activos por usuarios vía gRPC", ex);
            return new Dictionary<Guid, PerfilRespuestaGrpc?>();
        }
    }
}

