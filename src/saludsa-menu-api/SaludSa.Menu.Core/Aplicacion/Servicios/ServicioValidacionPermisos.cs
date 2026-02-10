using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Aplicacion.DTOs;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Menu.Core.Puertos.Salida;

namespace SaludSa.Menu.Core.Aplicacion.Servicios;

/// <summary>
/// Servicio de aplicación para validación de permisos
/// </summary>
public class ServicioValidacionPermisos : IServicioValidacionPermisos
{
    private readonly IRepositorioValidacionPermisos _repositorio;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Constructor del servicio
    /// </summary>
    /// <param name="repositorio">Repositorio para acceso a permisos</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public ServicioValidacionPermisos(
        IRepositorioValidacionPermisos repositorio,
        ILoggerPort logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Valida si un usuario tiene permiso para acceder a una ruta API específica
    /// </summary>
    public async Task<ResultadoValidacionPermiso> ValidarPermisoAsync(
        Guid idUsuario,
        string rutaApi,
        string metodoHttp,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var permiso = await _repositorio.ObtenerPermisoPorRutaAsync(
                idUsuario,
                rutaApi,
                metodoHttp,
                cancellationToken);

            if (permiso == null)
            {
                return new ResultadoValidacionPermiso
                {
                    Permitido = false,
                    Mensaje = $"El usuario no tiene permiso para acceder a la ruta {rutaApi}"
                };
            }

            return new ResultadoValidacionPermiso
            {
                Permitido = true,
                Permiso = new PermisoDto
                {
                    IdPermiso = permiso.IdPermiso,
                    CodigoRecurso = permiso.CodigoRecurso,
                    NombreRecurso = permiso.NombreRecurso,
                    CodigoAccion = permiso.CodigoAccion,
                    NombreAccion = permiso.NombreAccion,
                    API = permiso.API,
                    DescripcionPermiso = permiso.DescripcionPermiso,
                    Activo = permiso.Activo,
                    SoloRequiereAutenticacion = permiso.SoloRequiereAutenticacion
                },
                Mensaje = permiso.SoloRequiereAutenticacion 
                    ? "Acceso permitido (solo requiere autenticación)" 
                    : "Permiso validado correctamente"
            };
        }
        catch (Exception ex)
        {
            _logger.Error(
                $"Error al validar permiso para usuario {idUsuario} en ruta {rutaApi}",
                ex);
            
            return new ResultadoValidacionPermiso
            {
                Permitido = false,
                Permiso = null,
                Mensaje = "Error al validar permiso"
            };
        }
    }

    /// <summary>
    /// Obtiene todos los permisos de un usuario
    /// </summary>
    public async Task<IEnumerable<PermisoDto>> ObtenerPermisosUsuarioAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var permisos = await _repositorio.ObtenerPermisosUsuarioAsync(
                idUsuario,
                cancellationToken);

            return permisos.Select(p => new PermisoDto
            {
                IdPermiso = p.IdPermiso,
                CodigoRecurso = p.CodigoRecurso,
                NombreRecurso = p.NombreRecurso,
                CodigoAccion = p.CodigoAccion,
                NombreAccion = p.NombreAccion,
                API = p.API,
                DescripcionPermiso = p.DescripcionPermiso,
                Activo = p.Activo,
                SoloRequiereAutenticacion = p.SoloRequiereAutenticacion
            });
        }
        catch (Exception ex)
        {
            _logger.Error(
                $"Error al obtener permisos del usuario {idUsuario}",
                ex);
            
            return Enumerable.Empty<PermisoDto>();
        }
    }
}
