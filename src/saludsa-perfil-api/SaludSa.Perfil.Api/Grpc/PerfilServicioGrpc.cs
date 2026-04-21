using Grpc.Core;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Perfil.Api.Grpc;
using SaludSa.Perfil.Core.Aplicacion.CasosDeUso;
using SaludSa.Perfil.Core.Puertos;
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
    private readonly IServicioMenuExterno _servicioMenuExterno;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Constructor del servicio gRPC
    /// </summary>
    /// <param name="repositorioPerfil">Repositorio para operaciones de perfil</param>
    /// <param name="repositorioUsuarioPerfil">Repositorio para operaciones de usuario-perfil</param>
    /// <param name="contexto">Contexto de base de datos</param>
    /// <param name="servicioMenuExterno">Servicio para resolver código de componente UI a ID</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public PerfilServicioGrpc(
        IRepositorioPerfil repositorioPerfil,
        IRepositorioUsuarioPerfil repositorioUsuarioPerfil,
        PerfilContextoDb contexto,
        IServicioMenuExterno servicioMenuExterno,
        ILoggerPort logger)
    {
        _repositorioPerfil = repositorioPerfil;
        _repositorioUsuarioPerfil = repositorioUsuarioPerfil;
        _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));
        _servicioMenuExterno = servicioMenuExterno ?? throw new ArgumentNullException(nameof(servicioMenuExterno));
        _logger = logger;
    }

    /// <summary>
    /// Obtiene un perfil por su ID
    /// </summary>
    /// <param name="request">Solicitud con el ID del perfil</param>
    /// <param name="context">Contexto de la llamada gRPC</param>
    /// <returns>Respuesta con los datos del perfil</returns>
    /// <exception cref="RpcException">Si el ID es inválido o el perfil no existe</exception>
    public override async Task<PerfilRespuestaGrpc> ObtenerPorId(
        ObtenerPerfilPorIdSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (!Guid.TryParse(request.IdPerfil, out var idPerfil))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "ID de perfil inválido"));
            }

            var perfil = await _repositorioPerfil.ObtenerPorIdAsync(idPerfil, context.CancellationToken);

            if (perfil == null)
            {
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
            _logger.Error(
                $"Error gRPC al obtener perfil por ID: {request.IdPerfil}. Status: {ex.StatusCode}, Mensaje: {ex.Status.Detail}",
                ex);
            throw new RpcException(new Status(ex.StatusCode, $"Error al obtener perfil por ID: {ex.Status.Detail}"));
        }
        catch (Exception ex)
        {
            _logger.Error(
                $"Error al obtener perfil por ID: {request.IdPerfil}",
                ex);
            throw new RpcException(new Status(StatusCode.Internal, $"Error interno: {ex.Message}"));
        }
    }

    /// <summary>
    /// Obtiene los nombres de varios perfiles por identificador en una sola operación.
    /// </summary>
    /// <param name="request">Lista de GUID de perfil en texto.</param>
    /// <param name="context">Contexto de la llamada gRPC.</param>
    /// <returns>Entradas id–nombre para los perfiles encontrados; omite IDs inválidos o inexistentes.</returns>
    public override async Task<ObtenerNombresPerfilesPorIdsRespuesta> ObtenerNombresPorIds(
        ObtenerNombresPerfilesPorIdsSolicitud request,
        ServerCallContext context)
    {
        try
        {
            var ids = new List<Guid>();
            foreach (var textoId in request.IdsPerfil)
            {
                if (Guid.TryParse(textoId, out var idPerfil) && idPerfil != Guid.Empty)
                {
                    ids.Add(idPerfil);
                }
            }

            var distintos = ids.Distinct().ToList();
            if (distintos.Count == 0)
            {
                return new ObtenerNombresPerfilesPorIdsRespuesta();
            }

            var filas = await _repositorioPerfil
                .ObtenerNombresPorIdsAsync(distintos, context.CancellationToken)
                .ConfigureAwait(false);

            var respuesta = new ObtenerNombresPerfilesPorIdsRespuesta();
            foreach (var (idPerfil, nombrePerfil) in filas)
            {
                respuesta.Entradas.Add(new EntradaNombrePerfilGrpc
                {
                    IdPerfil = idPerfil.ToString(),
                    NombrePerfil = nombrePerfil ?? string.Empty
                });
            }

            return respuesta;
        }
        catch (Exception ex)
        {
            _logger.Error("Error gRPC al obtener nombres de perfil por IDs.", ex);
            throw new RpcException(new Status(StatusCode.Internal, $"Error interno: {ex.Message}"));
        }
    }

    /// <summary>
    /// Verifica si un perfil existe y está activo
    /// </summary>
    /// <param name="request">Solicitud con el ID del perfil</param>
    /// <param name="context">Contexto de la llamada gRPC</param>
    /// <returns>Respuesta indicando si existe y está activo</returns>
    public override async Task<ExistePerfilRespuesta> ExisteYActivo(
        ExistePerfilSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (!Guid.TryParse(request.IdPerfil, out var idPerfil))
            {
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
            _logger.Error(
                $"Error al verificar existencia de perfil: {request.IdPerfil}",
                ex);
            return new ExistePerfilRespuesta
            {
                Existe = false,
                Activo = false
            };
        }
    }

    /// <summary>
    /// Obtiene el perfil activo de un usuario
    /// </summary>
    /// <param name="request">Solicitud con el ID del usuario</param>
    /// <param name="context">Contexto de la llamada gRPC</param>
    /// <returns>Respuesta con los datos del perfil activo</returns>
    /// <exception cref="RpcException">Si el ID es inválido o no se encuentra perfil activo</exception>
    public override async Task<PerfilRespuestaGrpc> ObtenerPerfilActivoPorUsuario(
        ObtenerPerfilActivoPorUsuarioSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (!Guid.TryParse(request.IdUsuario, out var idUsuario))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "ID de usuario inválido"));
            }

            var perfilUsuario = await _repositorioUsuarioPerfil.ObtenerPerfilActivoPorUsuarioAsync(
                idUsuario,
                context.CancellationToken);

            if (perfilUsuario == null)
            {
                throw new RpcException(new Status(StatusCode.NotFound, $"No se encontró perfil activo para el usuario {idUsuario}"));
            }

            var perfil = await _repositorioPerfil.ObtenerPorIdAsync(perfilUsuario.IdPerfil, context.CancellationToken);

            if (perfil == null)
            {
                throw new RpcException(new Status(StatusCode.NotFound, $"Perfil con ID {perfilUsuario.IdPerfil} no encontrado"));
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
            _logger.Error(
                $"Error gRPC al obtener perfil activo por usuario: {request.IdUsuario}. Status: {ex.StatusCode}, Mensaje: {ex.Status.Detail}",
                ex);
            throw new RpcException(new Status(ex.StatusCode, $"Error al obtener perfil activo por usuario: {ex.Status.Detail}"));
        }
        catch (Exception ex)
        {
            _logger.Error(
                $"Error al obtener perfil activo por usuario: {request.IdUsuario}",
                ex);
            throw new RpcException(new Status(StatusCode.Internal, $"Error interno: {ex.Message}"));
        }
    }

    /// <summary>
    /// Asigna un perfil a un usuario
    /// </summary>
    /// <param name="request">Solicitud con IDs de usuario, perfil y compañía</param>
    /// <param name="context">Contexto de la llamada gRPC</param>
    /// <returns>Respuesta indicando éxito o error de la asignación</returns>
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
                return new AsignarPerfilAUsuarioRespuesta
                {
                    Exito = false,
                    Mensaje = $"Perfil con ID {idPerfil} no encontrado o inactivo"
                };
            }

            // Verificar que el perfil pertenece al tenant (idCompania es IdTenant de CompaniaNegocio)
            if (perfil.IdCompania != idCompania)
            {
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
            _logger.Error(
                $"Error al asignar perfil {request.IdPerfil} a usuario {request.IdUsuario}",
                ex);
            return new AsignarPerfilAUsuarioRespuesta
            {
                Exito = false,
                Mensaje = $"Error interno: {ex.Message}"
            };
        }
    }

    /// <summary>
    /// Actualiza el perfil asignado a un usuario
    /// </summary>
    /// <param name="request">Solicitud con IDs de usuario, perfil y compañía</param>
    /// <param name="context">Contexto de la llamada gRPC</param>
    /// <returns>Respuesta indicando éxito o error de la actualización</returns>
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
                return new ActualizarPerfilUsuarioRespuesta
                {
                    Exito = false,
                    Mensaje = $"Perfil con ID {idPerfil} no encontrado o inactivo"
                };
            }

            // Verificar que el perfil pertenece al tenant (idCompania es IdTenant de CompaniaNegocio)
            if (perfil.IdCompania != idCompania)
            {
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
            _logger.Error(
                $"Error al actualizar perfil {request.IdPerfil} de usuario {request.IdUsuario}",
                ex);
            return new ActualizarPerfilUsuarioRespuesta
            {
                Exito = false,
                Mensaje = $"Error interno: {ex.Message}"
            };
        }
    }

    /// <summary>
    /// Obtiene todos los perfiles activos de una compañía
    /// </summary>
    /// <param name="request">Solicitud con el ID de compañía (opcional)</param>
    /// <param name="context">Contexto de la llamada gRPC</param>
    /// <returns>Respuesta con la lista de perfiles activos</returns>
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

            var perfiles = await _repositorioPerfil.ConsultarTodosLosPerfilesAsync(idCompania, idComponenteUI: null, context.CancellationToken);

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
            _logger.Error(
                $"Error al obtener perfiles por compañía: {request.IdCompania}",
                ex);
            return new ListaPerfilesRespuesta
            {
                Exito = false,
                Mensaje = $"Error interno: {ex.Message}",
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
                return new UsuariosPorPerfilesRespuesta { Total = 0 };
            }
            
            var idPerfiles = ParsearYValidarIdPerfiles(request.IdPerfiles);
            
            if (idPerfiles.Count == 0)
            {
                return new UsuariosPorPerfilesRespuesta { Total = 0 };
            }
            
            var idCompania = ValidarYParsearIdCompania(request.IdCompania);
            
            var usuariosConPerfiles = await ObtenerUsuariosConPerfilesAsync(
                idPerfiles, 
                idCompania, 
                context.CancellationToken);
            
            var usuariosDistintos = AgruparUsuariosDistintos(usuariosConPerfiles);
            
            var respuesta = ConstruirRespuestaUsuariosPorPerfiles(usuariosDistintos);
            
            return respuesta;
        }
        catch (Exception ex)
        {
            _logger.Error(
                $"Error al obtener usuarios por perfiles",
                ex);
            throw new RpcException(new Status(StatusCode.Internal, "Error al obtener usuarios por perfiles"));
        }
    }

    /// <summary>
    /// Obtiene los IDs de usuarios que tienen un perfil con un ComponenteUI cuyo CodigoComponente coincide con el parámetro.
    /// </summary>
    /// <param name="request">Solicitud con id_compania y codigo_componente_ui</param>
    /// <param name="context">Contexto de la llamada gRPC</param>
    /// <returns>Respuesta con lista de IDs de usuarios (misma estructura que ObtenerUsuariosPorPerfiles)</returns>
    public override async Task<UsuariosPorPerfilesRespuesta> ObtenerUsuariosPorCodigoComponenteUI(
        ObtenerUsuariosPorCodigoComponenteUISolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.CodigoComponenteUi))
            {
                return new UsuariosPorPerfilesRespuesta { Total = 0 };
            }

            var idCompania = ValidarYParsearIdCompania(request.IdCompania);

            var componente = await _servicioMenuExterno.ObtenerComponentePorCodigoAsync(
                request.CodigoComponenteUi.Trim(),
                context.CancellationToken);

            if (componente == null)
            {
                return new UsuariosPorPerfilesRespuesta { Total = 0 };
            }

            var perfilesConComponente = await _repositorioPerfil.ConsultarTodosLosPerfilesAsync(
                idCompania,
                componente.Id,
                context.CancellationToken);

            var idPerfiles = perfilesConComponente.Select(p => p.IdPerfil).ToList();
            if (idPerfiles.Count == 0)
            {
                return new UsuariosPorPerfilesRespuesta { Total = 0 };
            }

            var usuariosConPerfiles = await ObtenerUsuariosConPerfilesAsync(
                idPerfiles,
                idCompania,
                context.CancellationToken);

            var usuariosDistintos = AgruparUsuariosDistintos(usuariosConPerfiles);
            return ConstruirRespuestaUsuariosPorPerfiles(usuariosDistintos);
        }
        catch (Exception ex)
        {
            _logger.Error("Error al obtener usuarios por código componente UI", ex);
            throw new RpcException(new Status(StatusCode.Internal, "Error al obtener usuarios por código componente UI"));
        }
    }

    /// <summary>
    /// Parsea y valida una lista de IDs de perfiles
    /// </summary>
    /// <param name="idPerfiles">Lista de IDs en formato string</param>
    /// <returns>Lista de GUIDs válidos</returns>
    private static List<Guid> ParsearYValidarIdPerfiles(IEnumerable<string> idPerfiles)
    {
        return idPerfiles
            .Where(id => Guid.TryParse(id, out _))
            .Select(id => Guid.Parse(id))
            .ToList();
    }


    /// <summary>
    /// Obtiene usuarios que tienen alguno de los perfiles especificados
    /// </summary>
    /// <param name="idPerfiles">Lista de IDs de perfiles</param>
    /// <param name="idCompania">ID de la compañía</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de usuarios con sus perfiles</returns>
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

    /// <summary>
    /// Agrupa usuarios distintos eliminando duplicados
    /// </summary>
    /// <param name="usuariosConPerfiles">Lista de usuarios con perfiles</param>
    /// <returns>Lista de usuarios únicos</returns>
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

    /// <summary>
    /// Construye la respuesta gRPC con usuarios agrupados
    /// </summary>
    /// <param name="usuariosDistintos">Lista de usuarios únicos</param>
    /// <returns>Respuesta gRPC con usuarios y perfiles</returns>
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
                return new PerfilesActivosRespuesta();
            }
            
            var idCompania = ValidarYParsearIdCompania(request.IdCompania);
            
            var perfilesUsuarios = await ObtenerPerfilesUsuariosAsync(
                userIds, 
                idCompania, 
                context.CancellationToken);
            
            var respuesta = MapearUsuariosAPerfiles(userIds, perfilesUsuarios);
            
            return respuesta;
        }
        catch (Exception ex)
        {
            _logger.Error(
                $"Error al obtener perfiles activos por usuarios",
                ex);
            throw new RpcException(new Status(StatusCode.Internal, "Error al obtener perfiles de usuarios"));
        }
    }

    /// <summary>
    /// Parsea y valida una lista de IDs de usuarios
    /// </summary>
    /// <param name="idUsuarios">Lista de IDs en formato string</param>
    /// <returns>Lista de GUIDs válidos</returns>
    private static List<Guid> ParsearYValidarUserIds(IEnumerable<string> idUsuarios)
    {
        return idUsuarios
            .Where(id => Guid.TryParse(id, out _))
            .Select(id => Guid.Parse(id))
            .ToList();
    }

    /// <summary>
    /// Valida y parsea el ID de compañía
    /// </summary>
    /// <param name="idCompania">ID de compañía en formato string</param>
    /// <returns>GUID del ID de compañía</returns>
    /// <exception cref="RpcException">Si el ID es inválido o está vacío</exception>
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

    /// <summary>
    /// Mapea usuarios a sus perfiles activos
    /// </summary>
    /// <param name="userIds">Lista de IDs de usuarios</param>
    /// <param name="perfilesUsuarios">Lista de asignaciones de perfiles</param>
    /// <returns>Respuesta gRPC con perfiles por usuario</returns>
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

    /// <summary>
    /// Crea información de perfil activo desde una asignación
    /// </summary>
    /// <param name="perfilUsuario">Asignación de perfil a usuario</param>
    /// <returns>Información del perfil activo</returns>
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

    /// <summary>
    /// Crea información de perfil vacía cuando el usuario no tiene perfil
    /// </summary>
    /// <returns>Información de perfil vacía</returns>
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


    /// <summary>
    /// Obtiene los IDs de ComponentesUI asignados al perfil activo de un usuario.
    /// Con <see cref="ObtenerComponentesUIUsuarioSolicitud.SoloAsignadosVisiblesEnPerfil"/> en false (predeterminado), incluye toda relación activa (compatibilidad con Menu API).
    /// Con true, solo <c>PerfilComponenteUI</c> con <c>EsVisible</c> (p. ej. armado de <c>CodigoPerfil</c> en Ventas).
    /// </summary>
    /// <param name="request">Solicitud con el ID del usuario</param>
    /// <param name="context">Contexto de la llamada gRPC</param>
    /// <returns>Respuesta con los IDs de ComponentesUI del usuario</returns>
    public override async Task<ObtenerComponentesUIUsuarioRespuesta> ObtenerComponentesUIUsuario(
        ObtenerComponentesUIUsuarioSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (!Guid.TryParse(request.IdUsuario, out var idUsuario))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "ID de usuario inválido"));
            }

            // Obtener el perfil activo del usuario
            var perfilUsuario = await _repositorioUsuarioPerfil.ObtenerPerfilActivoPorUsuarioAsync(
                idUsuario,
                context.CancellationToken);

            if (perfilUsuario == null)
            {
                return new ObtenerComponentesUIUsuarioRespuesta
                {
                    TienePerfil = false,
                    IdPerfil = string.Empty
                };
            }

            // Obtener los ComponentesUI del perfil
            var perfil = await _contexto.Perfiles
                .Include(p => p.PerfilComponentesUI)
                .Where(p => p.IdPerfil == perfilUsuario.IdPerfil && p.Activo)
                .FirstOrDefaultAsync(context.CancellationToken);

            if (perfil == null)
            {
                return new ObtenerComponentesUIUsuarioRespuesta
                {
                    TienePerfil = false,
                    IdPerfil = perfilUsuario.IdPerfil.ToString()
                };
            }

            // Activos en la relación; opcionalmente solo los visibles en el perfil (PerfilComponenteUI.EsVisible)
            var relaciones = perfil.PerfilComponentesUI.Where(pc => pc.Activo);
            if (request.SoloAsignadosVisiblesEnPerfil)
            {
                relaciones = relaciones.Where(pc => pc.EsVisible);
            }

            var idComponentesUI = relaciones
                .Select(pc => pc.IdComponenteUI.ToString())
                .ToList();

            return new ObtenerComponentesUIUsuarioRespuesta
            {
                TienePerfil = true,
                IdPerfil = perfil.IdPerfil.ToString(),
                IdComponentesUi = { idComponentesUI }
            };
        }
        catch (RpcException ex)
        {
            _logger.Error(
                $"Error gRPC al obtener ComponentesUI del usuario: {request.IdUsuario}. Status: {ex.StatusCode}, Mensaje: {ex.Status.Detail}",
                ex);
            throw new RpcException(new Status(ex.StatusCode, $"Error al obtener ComponentesUI del usuario: {ex.Status.Detail}"));
        }
        catch (Exception ex)
        {
            _logger.Error(
                $"Error al obtener ComponentesUI del usuario {request.IdUsuario}",
                ex);
            throw new RpcException(new Status(StatusCode.Internal, $"Error interno: {ex.Message}"));
        }
    }
}

