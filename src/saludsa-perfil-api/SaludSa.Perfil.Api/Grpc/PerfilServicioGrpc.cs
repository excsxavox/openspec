using Grpc.Core;
using SaludSa.Perfil.Api.Grpc;
using SaludSa.Perfil.Core.Aplicacion.CasosDeUso;
using SaludSa.Perfil.Core.Puertos;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using SaludSa.Perfil.Core.Dominio.Entidades;
using SaludSa.Perfil.Infraestructura.Persistencia;

namespace SaludSa.Perfil.Api.Grpc;

/// <summary>
/// DTO auxiliar para usuarios con perfiles
/// </summary>
internal class UsuarioConPerfilDto
{
    public Guid IdUsuario { get; set; }
    public Guid IdPerfil { get; set; }
    public string NombrePerfil { get; set; } = string.Empty;
}

/// <summary>
/// DTO auxiliar para usuarios agrupados
/// </summary>
internal class UsuarioAgrupadoDto
{
    public Guid IdUsuario { get; set; }
    public string NombrePerfil { get; set; } = string.Empty;
}

/// <summary>
/// Implementación del servicio gRPC de Perfiles
/// </summary>
public class PerfilServicioGrpc : PerfilGrpc.PerfilGrpcBase
{
    private const string MensajeIdsInvalidos = "IDs inválidos en la solicitud";
    
    private readonly IRepositorioPerfil _repositorioPerfil;
    private readonly IRepositorioUsuarioPerfil _repositorioUsuarioPerfil;
    private readonly PerfilContextoDb _contexto;
    private readonly ILogger<PerfilServicioGrpc> _logger;

    public PerfilServicioGrpc(
        IRepositorioPerfil repositorioPerfil,
        IRepositorioUsuarioPerfil repositorioUsuarioPerfil,
        PerfilContextoDb contexto,
        ILogger<PerfilServicioGrpc> logger)
    {
        _repositorioPerfil = repositorioPerfil;
        _repositorioUsuarioPerfil = repositorioUsuarioPerfil;
        _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));
        _logger = logger;
    }

    public override async Task<PerfilRespuestaGrpc> ObtenerPorId(
        ObtenerPerfilPorIdSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (!Guid.TryParse(request.IdPerfil, out var idPerfil))
            {
                var idPerfilInvalido = request.IdPerfil;
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("ID de perfil inválido: {IdPerfil}", idPerfilInvalido);
                }
                throw new RpcException(new Status(StatusCode.InvalidArgument, "ID de perfil inválido"));
            }

            var perfil = await _repositorioPerfil.ObtenerPorIdAsync(idPerfil, context.CancellationToken);

            if (perfil == null)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("Perfil no encontrado: {IdPerfil}", idPerfil);
                }
                throw new RpcException(new Status(StatusCode.NotFound, $"Perfil con ID {idPerfil} no encontrado"));
            }

            return new PerfilRespuestaGrpc
            {
                IdPerfil = perfil.IdPerfil.ToString(),
                CodigoPerfil = perfil.CodigoPerfil,
                NombrePerfil = perfil.NombrePerfil,
                DescripcionPerfil = perfil.DescripcionPerfil ?? string.Empty,
                IdCompania = perfil.IdCompania.ToString(), // IdTenant de CompaniaNegocio
                Activo = perfil.Activo
            };
        }
        catch (RpcException ex)
        {
            var statusCode = ex.StatusCode;
            var mensaje = ex.Status.Detail;
            var idPerfilRequest = request.IdPerfil;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error gRPC al obtener perfil por ID: {IdPerfil}. Status: {StatusCode}, Mensaje: {Mensaje}", 
                    idPerfilRequest, statusCode, mensaje);
            }
            throw new RpcException(new Status(ex.StatusCode, $"Error al obtener perfil por ID: {mensaje}"));
        }
        catch (Exception ex)
        {
            var mensajeEx = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener perfil por ID");
            }
            throw new RpcException(new Status(StatusCode.Internal, $"Error interno: {mensajeEx}"));
        }
    }

    public override async Task<ExistePerfilRespuesta> ExisteYActivo(
        ExistePerfilSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (!Guid.TryParse(request.IdPerfil, out var idPerfil))
            {
                var idPerfilInvalido = request.IdPerfil;
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("ID de perfil inválido: {IdPerfil}", idPerfilInvalido);
                }
                return new ExistePerfilRespuesta
                {
                    Existe = false,
                    Activo = false
                };
            }

            var perfil = await _repositorioPerfil.ObtenerPorIdAsync(idPerfil, context.CancellationToken);

            return new ExistePerfilRespuesta
            {
                Existe = perfil != null,
                Activo = perfil?.Activo ?? false
            };
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al verificar existencia de perfil");
            }
            return new ExistePerfilRespuesta
            {
                Existe = false,
                Activo = false
            };
        }
    }

    public override async Task<PerfilRespuestaGrpc> ObtenerPerfilActivoPorUsuario(
        ObtenerPerfilActivoPorUsuarioSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (!Guid.TryParse(request.IdUsuario, out var idUsuario))
            {
                var idUsuarioInvalido = request.IdUsuario;
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("ID de usuario inválido: {IdUsuario}", idUsuarioInvalido);
                }
                throw new RpcException(new Status(StatusCode.InvalidArgument, "ID de usuario inválido"));
            }

            var perfilUsuario = await _repositorioUsuarioPerfil.ObtenerPerfilActivoPorUsuarioAsync(
                idUsuario,
                context.CancellationToken);

            if (perfilUsuario == null)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("No se encontró perfil activo para usuario: {IdUsuario}", idUsuario);
                }
                throw new RpcException(new Status(StatusCode.NotFound, $"No se encontró perfil activo para el usuario {idUsuario}"));
            }

            var perfil = await _repositorioPerfil.ObtenerPorIdAsync(perfilUsuario.IdPerfil, context.CancellationToken);

            if (perfil == null)
            {
                var idPerfilNoEncontrado = perfilUsuario.IdPerfil;
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("Perfil no encontrado: {IdPerfil}", idPerfilNoEncontrado);
                }
                throw new RpcException(new Status(StatusCode.NotFound, $"Perfil con ID {idPerfilNoEncontrado} no encontrado"));
            }

            return new PerfilRespuestaGrpc
            {
                IdPerfil = perfil.IdPerfil.ToString(),
                CodigoPerfil = perfil.CodigoPerfil,
                NombrePerfil = perfil.NombrePerfil,
                DescripcionPerfil = perfil.DescripcionPerfil ?? string.Empty,
                IdCompania = perfil.IdCompania.ToString(), // IdTenant de CompaniaNegocio
                Activo = perfil.Activo
            };
        }
        catch (RpcException ex)
        {
            var statusCode = ex.StatusCode;
            var mensaje = ex.Status.Detail;
            var idUsuarioRequest = request.IdUsuario;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error gRPC al obtener perfil activo por usuario: {IdUsuario}. Status: {StatusCode}, Mensaje: {Mensaje}", 
                    idUsuarioRequest, statusCode, mensaje);
            }
            throw new RpcException(new Status(ex.StatusCode, $"Error al obtener perfil activo por usuario: {mensaje}"));
        }
        catch (Exception ex)
        {
            var mensajeEx = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener perfil activo por usuario");
            }
            throw new RpcException(new Status(StatusCode.Internal, $"Error interno: {mensajeEx}"));
        }
    }

    public override async Task<AsignarPerfilAUsuarioRespuesta> AsignarPerfilAUsuario(
        AsignarPerfilAUsuarioSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (!Guid.TryParse(request.IdUsuario, out var idUsuario) ||
                !Guid.TryParse(request.IdPerfil, out var idPerfil) ||
                !Guid.TryParse(request.IdCompania, out var idCompania))
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning(MensajeIdsInvalidos);
                }
                return new AsignarPerfilAUsuarioRespuesta
                {
                    Exito = false,
                    Mensaje = MensajeIdsInvalidos
                };
            }

            // Verificar que el perfil existe y está activo
            var perfil = await _repositorioPerfil.ObtenerPorIdAsync(idPerfil, context.CancellationToken);
            if (perfil == null || !perfil.Activo)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("Perfil no encontrado o inactivo: {IdPerfil}", idPerfil);
                }
                return new AsignarPerfilAUsuarioRespuesta
                {
                    Exito = false,
                    Mensaje = $"Perfil con ID {idPerfil} no encontrado o inactivo"
                };
            }

            // Verificar que el perfil pertenece al tenant (idCompania es IdTenant de CompaniaNegocio)
            if (perfil.IdCompania != idCompania)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("El perfil {IdPerfil} no pertenece al tenant {IdTenant}", idPerfil, idCompania);
                }
                return new AsignarPerfilAUsuarioRespuesta
                {
                    Exito = false,
                    Mensaje = "El perfil no pertenece al tenant especificado"
                };
            }

            // Asignar perfil al usuario (el repositorio maneja la desactivación de perfiles anteriores)
            // idCompania es IdTenant de CompaniaNegocio
            await _repositorioUsuarioPerfil.AsignarPerfilAUsuarioAsync(idUsuario, idPerfil, idCompania, context.CancellationToken);

            return new AsignarPerfilAUsuarioRespuesta
            {
                Exito = true,
                Mensaje = "Perfil asignado exitosamente"
            };
        }
        catch (Exception ex)
        {
            var mensajeEx = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al asignar perfil a usuario");
            }
            return new AsignarPerfilAUsuarioRespuesta
            {
                Exito = false,
                Mensaje = $"Error interno: {mensajeEx}"
            };
        }
    }

    public override async Task<ActualizarPerfilUsuarioRespuesta> ActualizarPerfilUsuario(
        ActualizarPerfilUsuarioSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (!Guid.TryParse(request.IdUsuario, out var idUsuario) ||
                !Guid.TryParse(request.IdPerfil, out var idPerfil) ||
                !Guid.TryParse(request.IdCompania, out var idCompania))
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning(MensajeIdsInvalidos);
                }
                return new ActualizarPerfilUsuarioRespuesta
                {
                    Exito = false,
                    Mensaje = MensajeIdsInvalidos
                };
            }

            // Verificar que el perfil existe y está activo
            var perfil = await _repositorioPerfil.ObtenerPorIdAsync(idPerfil, context.CancellationToken);
            if (perfil == null || !perfil.Activo)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("Perfil no encontrado o inactivo: {IdPerfil}", idPerfil);
                }
                return new ActualizarPerfilUsuarioRespuesta
                {
                    Exito = false,
                    Mensaje = $"Perfil con ID {idPerfil} no encontrado o inactivo"
                };
            }

            // Verificar que el perfil pertenece al tenant (idCompania es IdTenant de CompaniaNegocio)
            if (perfil.IdCompania != idCompania)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("El perfil {IdPerfil} no pertenece al tenant {IdTenant}", idPerfil, idCompania);
                }
                return new ActualizarPerfilUsuarioRespuesta
                {
                    Exito = false,
                    Mensaje = "El perfil no pertenece al tenant especificado"
                };
            }

            // Actualizar el perfil del usuario (desactiva anteriores y crea uno nuevo)
            await _repositorioUsuarioPerfil.ActualizarPerfilUsuarioAsync(idUsuario, idPerfil, idCompania, context.CancellationToken);

            return new ActualizarPerfilUsuarioRespuesta
            {
                Exito = true,
                Mensaje = "Perfil actualizado exitosamente"
            };
        }
        catch (Exception ex)
        {
            var mensajeEx = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al actualizar perfil de usuario");
            }
            return new ActualizarPerfilUsuarioRespuesta
            {
                Exito = false,
                Mensaje = $"Error interno: {mensajeEx}"
            };
        }
    }

    public override async Task<ListaPerfilesRespuesta> ObtenerPerfilesPorCompania(
        ObtenerPerfilesPorCompaniaSolicitud request,
        ServerCallContext context)
    {
        try
        {
            Guid? idCompania = null;
            if (!string.IsNullOrWhiteSpace(request.IdCompania) && Guid.TryParse(request.IdCompania, out var idCompaniaParsed))
            {
                idCompania = idCompaniaParsed;
            }

            var perfiles = await _repositorioPerfil.ConsultarTodosLosPerfilesAsync(idCompania, context.CancellationToken);

            // Filtrar solo los activos y convertir a respuesta gRPC
            var perfilesActivos = perfiles
                .Where(p => p.Activo)
                .Select(p => new PerfilRespuestaGrpc
                {
                    IdPerfil = p.IdPerfil.ToString(),
                    CodigoPerfil = p.CodigoPerfil,
                    NombrePerfil = p.NombrePerfil,
                    DescripcionPerfil = p.DescripcionPerfil ?? string.Empty,
                    IdCompania = p.IdCompania.ToString(), // IdTenant de CompaniaNegocio
                    Activo = p.Activo
                })
                .ToList();

            return new ListaPerfilesRespuesta
            {
                Exito = true,
                Mensaje = $"Se encontraron {perfilesActivos.Count} perfiles activos",
                Perfiles = { perfilesActivos },
                TotalRegistros = perfilesActivos.Count
            };
        }
        catch (Exception ex)
        {
            var mensajeEx = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener perfiles por compañía");
            }
            return new ListaPerfilesRespuesta
            {
                Exito = false,
                Mensaje = $"Error interno: {mensajeEx}",
                Perfiles = { },
                TotalRegistros = 0
            };
        }
    }

    /// <summary>
    /// Obtiene los IDs de usuarios que tienen ALGUNO de los perfiles especificados
    /// Usado para filtrar en Usuario API antes de paginar
    /// </summary>
    public override async Task<UsuariosPorPerfilesRespuesta> ObtenerUsuariosPorPerfiles(
        ObtenerUsuariosPorPerfilesSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (request.IdPerfiles == null || request.IdPerfiles.Count == 0)
            {
                LogSinIdPerfiles();
                return new UsuariosPorPerfilesRespuesta { Total = 0 };
            }
            
            var idPerfiles = ParsearYValidarIdPerfiles(request.IdPerfiles);
            
            if (idPerfiles.Count == 0)
            {
                LogIdPerfilesInvalidos();
                return new UsuariosPorPerfilesRespuesta { Total = 0 };
            }
            
            LogInicioBuscarUsuarios(idPerfiles);
            
            var idCompania = ValidarYParsearIdCompania(request.IdCompania);
            
            var usuariosConPerfiles = await ObtenerUsuariosConPerfilesAsync(
                idPerfiles, 
                idCompania, 
                context.CancellationToken);
            
            var usuariosDistintos = AgruparUsuariosDistintos(usuariosConPerfiles);
            
            var respuesta = ConstruirRespuestaUsuariosPorPerfiles(usuariosDistintos);
            
            LogResultadoBuscarUsuarios(usuariosDistintos.Count);
            
            return respuesta;
        }
        catch (Exception ex)
        {
            LogErrorObtenerUsuariosPorPerfiles(ex);
            throw new RpcException(new Status(StatusCode.Internal, "Error al obtener usuarios por perfiles"));
        }
    }

    private void LogSinIdPerfiles()
    {
        if (_logger.IsEnabled(LogLevel.Warning))
        {
            _logger.LogWarning("ObtenerUsuariosPorPerfiles llamado sin IDs de perfiles");
        }
    }

    private static List<Guid> ParsearYValidarIdPerfiles(IEnumerable<string> idPerfiles)
    {
        return idPerfiles
            .Where(id => Guid.TryParse(id, out _))
            .Select(id => Guid.Parse(id))
            .ToList();
    }

    private void LogIdPerfilesInvalidos()
    {
        if (_logger.IsEnabled(LogLevel.Warning))
        {
            _logger.LogWarning("ObtenerUsuariosPorPerfiles: Ningún ID de perfil válido proporcionado");
        }
    }

    private void LogInicioBuscarUsuarios(List<Guid> idPerfiles)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Buscando usuarios con perfiles: {Perfiles}", 
                string.Join(", ", idPerfiles));
        }
    }

    private async Task<List<UsuarioConPerfilDto>> ObtenerUsuariosConPerfilesAsync(
        List<Guid> idPerfiles,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        var ahora = DateTime.UtcNow;
        
        var query = _contexto.UsuarioPerfiles
            .Include(up => up.Perfil)
            .Where(up => idPerfiles.Contains(up.IdPerfil)
                && up.Activo
                && up.Perfil.Activo
                && up.IdCompania == idCompania
                && up.Perfil.IdCompania == idCompania
                && up.VigenteDesde <= ahora
                && (!up.VigenteHasta.HasValue || up.VigenteHasta.Value >= ahora));
        
        return await query
            .Select(up => new UsuarioConPerfilDto
            { 
                IdUsuario = up.IdUsuario, 
                IdPerfil = up.IdPerfil,
                NombrePerfil = up.Perfil.NombrePerfil 
            })
            .ToListAsync(cancellationToken);
    }

    private static List<UsuarioAgrupadoDto> AgruparUsuariosDistintos(List<UsuarioConPerfilDto> usuariosConPerfiles)
    {
        return usuariosConPerfiles
            .GroupBy(x => x.IdUsuario)
            .Select(g => new UsuarioAgrupadoDto
            {
                IdUsuario = g.Key,
                NombrePerfil = g.First().NombrePerfil
            })
            .ToList();
    }

    private static UsuariosPorPerfilesRespuesta ConstruirRespuestaUsuariosPorPerfiles(List<UsuarioAgrupadoDto> usuariosDistintos)
    {
        var respuesta = new UsuariosPorPerfilesRespuesta
        {
            Total = usuariosDistintos.Count
        };
        
        respuesta.IdUsuarios.AddRange(
            usuariosDistintos.Select(u => u.IdUsuario.ToString()));
        
        foreach (var usuario in usuariosDistintos)
        {
            respuesta.PerfilesPorUsuario.Add(
                usuario.IdUsuario.ToString(), 
                usuario.NombrePerfil);
        }
        
        return respuesta;
    }

    private void LogResultadoBuscarUsuarios(int count)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "ObtenerUsuariosPorPerfiles: {Count} usuarios encontrados con perfiles solicitados", 
                count);
        }
    }

    private void LogErrorObtenerUsuariosPorPerfiles(Exception ex)
    {
        if (_logger.IsEnabled(LogLevel.Error))
        {
            _logger.LogError(ex, "Error al obtener usuarios por perfiles");
        }
    }

    /// <summary>
    /// Obtiene información de perfiles activos para múltiples usuarios (batch)
    /// Usado para mostrar nombres de perfiles en listados
    /// </summary>
    public override async Task<PerfilesActivosRespuesta> ObtenerPerfilesActivosPorUsuarios(
        ObtenerPerfilesActivosPorUsuariosSolicitud request,
        ServerCallContext context)
    {
        try
        {
            var userIds = ParsearYValidarUserIds(request.IdUsuarios);
            
            if (userIds.Count == 0)
            {
                LogSinUserIds();
                return new PerfilesActivosRespuesta();
            }
            
            LogInicioObtenerPerfiles(userIds.Count);
            
            var idCompania = ValidarYParsearIdCompania(request.IdCompania);
            
            var perfilesUsuarios = await ObtenerPerfilesUsuariosAsync(
                userIds, 
                idCompania, 
                context.CancellationToken);
            
            var respuesta = MapearUsuariosAPerfiles(userIds, perfilesUsuarios);
            
            LogResultadoObtenerPerfiles(respuesta, userIds.Count);
            
            return respuesta;
        }
        catch (Exception ex)
        {
            LogErrorObtenerPerfiles(ex);
            throw new RpcException(new Status(StatusCode.Internal, "Error al obtener perfiles de usuarios"));
        }
    }

    private static List<Guid> ParsearYValidarUserIds(IEnumerable<string> idUsuarios)
    {
        return idUsuarios
            .Where(id => Guid.TryParse(id, out _))
            .Select(id => Guid.Parse(id))
            .ToList();
    }

    private void LogSinUserIds()
    {
        if (_logger.IsEnabled(LogLevel.Warning))
        {
            _logger.LogWarning("ObtenerPerfilesActivosPorUsuarios llamado sin IDs de usuarios");
        }
    }

    private void LogInicioObtenerPerfiles(int count)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Obteniendo perfiles activos para {Count} usuarios", 
                count);
        }
    }

    private static Guid ValidarYParsearIdCompania(string? idCompania)
    {
        if (string.IsNullOrWhiteSpace(idCompania) || 
            !Guid.TryParse(idCompania, out var idCompaniaParsed))
        {
            throw new RpcException(new Status(
                StatusCode.InvalidArgument, 
                "IdCompania es obligatorio para filtrar tabla PerfilUsuario"));
        }

        return idCompaniaParsed;
    }

    private async Task<List<PerfilUsuario>> ObtenerPerfilesUsuariosAsync(
        List<Guid> userIds,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        var ahora = DateTime.UtcNow;
        
        return await _contexto.UsuarioPerfiles
            .Include(up => up.Perfil)
            .Where(up => userIds.Contains(up.IdUsuario)
                && up.Activo
                && up.Perfil.Activo
                && up.IdCompania == idCompania
                && up.Perfil.IdCompania == idCompania
                && up.VigenteDesde <= ahora
                && (!up.VigenteHasta.HasValue || up.VigenteHasta.Value >= ahora))
            .ToListAsync(cancellationToken);
    }

    private static PerfilesActivosRespuesta MapearUsuariosAPerfiles(
        List<Guid> userIds,
        List<PerfilUsuario> perfilesUsuarios)
    {
        var respuesta = new PerfilesActivosRespuesta();
        
        foreach (var userId in userIds)
        {
            var perfilUsuario = ObtenerPerfilMasReciente(perfilesUsuarios, userId);
            
            if (perfilUsuario != null)
            {
                respuesta.PerfilesPorUsuario.Add(
                    userId.ToString(), 
                    CrearPerfilActivoInfo(perfilUsuario));
            }
            else
            {
                respuesta.PerfilesPorUsuario.Add(
                    userId.ToString(), 
                    CrearPerfilActivoInfoVacio());
            }
        }
        
        return respuesta;
    }

    private static PerfilUsuario? ObtenerPerfilMasReciente(
        List<PerfilUsuario> perfilesUsuarios,
        Guid userId)
    {
        return perfilesUsuarios
            .Where(pu => pu.IdUsuario == userId)
            .OrderByDescending(pu => pu.FechaAsignacion)
            .FirstOrDefault();
    }

    private static PerfilActivoInfo CrearPerfilActivoInfo(PerfilUsuario perfilUsuario)
    {
        return new PerfilActivoInfo
        {
            IdPerfil = perfilUsuario.IdPerfil.ToString(),
            CodigoPerfil = perfilUsuario.Perfil.CodigoPerfil,
            NombrePerfil = perfilUsuario.Perfil.NombrePerfil,
            TienePerfil = true
        };
    }

    private static PerfilActivoInfo CrearPerfilActivoInfoVacio()
    {
        return new PerfilActivoInfo
        {
            TienePerfil = false,
            NombrePerfil = string.Empty,
            CodigoPerfil = string.Empty,
            IdPerfil = string.Empty
        };
    }

    private void LogResultadoObtenerPerfiles(
        PerfilesActivosRespuesta respuesta,
        int totalUsuarios)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            var conPerfiles = respuesta.PerfilesPorUsuario.Count(kvp => kvp.Value.TienePerfil);
            _logger.LogInformation(
                "ObtenerPerfilesActivosPorUsuarios: {ConPerfiles} de {Total} usuarios tienen perfiles activos", 
                conPerfiles,
                totalUsuarios);
        }
    }

    private void LogErrorObtenerPerfiles(Exception ex)
    {
        if (_logger.IsEnabled(LogLevel.Error))
        {
            _logger.LogError(ex, "Error al obtener perfiles activos por usuarios");
        }
    }
}

