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
            // Validate input
            if (request.IdPerfiles == null || !request.IdPerfiles.Any())
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("ObtenerUsuariosPorPerfiles llamado sin IDs de perfiles");
                }
                return new UsuariosPorPerfilesRespuesta { Total = 0 };
            }
            
            // Parse profile IDs
            var idPerfiles = request.IdPerfiles
                .Where(id => Guid.TryParse(id, out _))
                .Select(id => Guid.Parse(id))
                .ToList();
            
            if (!idPerfiles.Any())
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("ObtenerUsuariosPorPerfiles: Ningún ID de perfil válido proporcionado");
                }
                return new UsuariosPorPerfilesRespuesta { Total = 0 };
            }
            
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Buscando usuarios con perfiles: {Perfiles}", 
                    string.Join(", ", idPerfiles));
            }
            
            var ahora = DateTime.UtcNow;
            // In proto3, optional bool fields use HasXxx to check if set
            var soloActivos = request.HasSoloActivos ? request.SoloActivos : true;
            
            // Parse and VALIDATE idCompania (MANDATORY)
            if (string.IsNullOrWhiteSpace(request.IdCompania) || 
                !Guid.TryParse(request.IdCompania, out var idCompania))
            {
                throw new RpcException(new Status(
                    StatusCode.InvalidArgument, 
                    "IdCompania es obligatorio y debe ser un GUID válido"));
            }
            
            // Build query with MANDATORY company filters
            // Filter by:
            // 1. PerfilUsuario.IdCompania (relationship table)
            // 2. Perfil.IdCompania (profile table)
            var query = _contexto.UsuarioPerfiles
                .Include(up => up.Perfil)
                .Where(up => idPerfiles.Contains(up.IdPerfil)  // Filter by requested profiles
                    && up.Activo                               // Only active relationships
                    && up.Perfil.Activo                        // Only active profiles
                    && up.IdCompania == idCompania             // ✅ MANDATORY: Filter PerfilUsuario table by company
                    && up.Perfil.IdCompania == idCompania      // ✅ MANDATORY: Filter Perfil table by company
                    && up.VigenteDesde <= ahora
                    && (!up.VigenteHasta.HasValue || up.VigenteHasta.Value >= ahora));
            
            // Execute query and get distinct user IDs
            var usuariosConPerfiles = await query
                .Select(up => new 
                { 
                    up.IdUsuario, 
                    up.IdPerfil,
                    up.Perfil.NombrePerfil 
                })
                .ToListAsync(context.CancellationToken);
            
            // Group by user to get distinct users (a user might have multiple of the requested profiles)
            var usuariosDistintos = usuariosConPerfiles
                .GroupBy(x => x.IdUsuario)
                .Select(g => new
                {
                    IdUsuario = g.Key,
                    // Take the most recent profile assignment
                    NombrePerfil = g.First().NombrePerfil
                })
                .ToList();
            
            var respuesta = new UsuariosPorPerfilesRespuesta
            {
                Total = usuariosDistintos.Count
            };
            
            respuesta.IdUsuarios.AddRange(
                usuariosDistintos.Select(u => u.IdUsuario.ToString()));
            
            // Optional: Include profile names in response for efficiency
            foreach (var usuario in usuariosDistintos)
            {
                respuesta.PerfilesPorUsuario.Add(
                    usuario.IdUsuario.ToString(), 
                    usuario.NombrePerfil);
            }
            
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "ObtenerUsuariosPorPerfiles: {Count} usuarios encontrados con perfiles solicitados", 
                    usuariosDistintos.Count);
            }
            
            return respuesta;
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener usuarios por perfiles");
            }
            throw new RpcException(new Status(StatusCode.Internal, "Error al obtener usuarios por perfiles"));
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
            var userIds = request.IdUsuarios
                .Where(id => Guid.TryParse(id, out _))
                .Select(id => Guid.Parse(id))
                .ToList();
            
            if (!userIds.Any())
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("ObtenerPerfilesActivosPorUsuarios llamado sin IDs de usuarios");
                }
                return new PerfilesActivosRespuesta();
            }
            
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Obteniendo perfiles activos para {Count} usuarios", 
                    userIds.Count);
            }
            
            // Parse and VALIDATE idCompania (MANDATORY)
            if (string.IsNullOrWhiteSpace(request.IdCompania) || 
                !Guid.TryParse(request.IdCompania, out var idCompania))
            {
                throw new RpcException(new Status(
                    StatusCode.InvalidArgument, 
                    "IdCompania es obligatorio para filtrar tabla PerfilUsuario"));
            }
            
            var ahora = DateTime.UtcNow;
            
            // Query PerfilUsuario with MANDATORY company filters
            // Filter by:
            // 1. PerfilUsuario.IdCompania (relationship table)
            // 2. Perfil.IdCompania (profile table)
            var perfilesUsuarios = await _contexto.UsuarioPerfiles
                .Include(up => up.Perfil)
                .Where(up => userIds.Contains(up.IdUsuario)        // Filter by requested users
                    && up.Activo                                    // Only active relationships
                    && up.Perfil.Activo                             // Only active profiles
                    && up.IdCompania == idCompania                  // ✅ MANDATORY: Filter PerfilUsuario by company
                    && up.Perfil.IdCompania == idCompania           // ✅ MANDATORY: Filter Perfil by company
                    && up.VigenteDesde <= ahora
                    && (!up.VigenteHasta.HasValue || up.VigenteHasta.Value >= ahora))
                .ToListAsync(context.CancellationToken);
            
            var respuesta = new PerfilesActivosRespuesta();
            
            // Map each user to their profile (or mark as no profile)
            foreach (var userId in userIds)
            {
                var perfilUsuario = perfilesUsuarios
                    .Where(pu => pu.IdUsuario == userId)
                    .OrderByDescending(pu => pu.FechaAsignacion)
                    .FirstOrDefault();
                
                if (perfilUsuario != null)
                {
                    respuesta.PerfilesPorUsuario.Add(userId.ToString(), new PerfilActivoInfo
                    {
                        IdPerfil = perfilUsuario.IdPerfil.ToString(),
                        CodigoPerfil = perfilUsuario.Perfil.CodigoPerfil,
                        NombrePerfil = perfilUsuario.Perfil.NombrePerfil,
                        TienePerfil = true
                    });
                }
                else
                {
                    respuesta.PerfilesPorUsuario.Add(userId.ToString(), new PerfilActivoInfo
                    {
                        TienePerfil = false,
                        NombrePerfil = string.Empty,
                        CodigoPerfil = string.Empty,
                        IdPerfil = string.Empty
                    });
                }
            }
            
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "ObtenerPerfilesActivosPorUsuarios: {ConPerfiles} de {Total} usuarios tienen perfiles activos", 
                    respuesta.PerfilesPorUsuario.Count(kvp => kvp.Value.TienePerfil),
                    userIds.Count);
            }
            
            return respuesta;
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener perfiles activos por usuarios");
            }
            throw new RpcException(new Status(StatusCode.Internal, "Error al obtener perfiles de usuarios"));
        }
    }
}

