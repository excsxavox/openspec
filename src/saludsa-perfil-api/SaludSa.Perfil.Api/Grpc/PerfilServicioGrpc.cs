using Grpc.Core;
using SaludSa.Perfil.Api.Grpc;
using SaludSa.Perfil.Core.Aplicacion.CasosDeUso;
using SaludSa.Perfil.Core.Puertos;
using Microsoft.Extensions.Logging;
using SaludSa.Perfil.Core.Dominio.Entidades;

namespace SaludSa.Perfil.Api.Grpc;

/// <summary>
/// Implementación del servicio gRPC de Perfiles
/// </summary>
public class PerfilServicioGrpc : PerfilGrpc.PerfilGrpcBase
{
    private const string MensajeIdsInvalidos = "IDs inválidos en la solicitud";
    
    private readonly IRepositorioPerfil _repositorioPerfil;
    private readonly IRepositorioUsuarioPerfil _repositorioUsuarioPerfil;
    private readonly ILogger<PerfilServicioGrpc> _logger;

    public PerfilServicioGrpc(
        IRepositorioPerfil repositorioPerfil,
        IRepositorioUsuarioPerfil repositorioUsuarioPerfil,
        ILogger<PerfilServicioGrpc> logger)
    {
        _repositorioPerfil = repositorioPerfil;
        _repositorioUsuarioPerfil = repositorioUsuarioPerfil;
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
}

