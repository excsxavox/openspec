using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Menu.Core.Aplicacion.DTOs;
using SaludSa.Menu.Core.Dominio.Entidades;
using SaludSa.Menu.Core.Puertos.Entrada;
using SaludSa.Menu.Core.Puertos.Salida;

namespace SaludSa.Menu.Core.Aplicacion.Servicios;

/// <summary>
/// Servicio de aplicación para operaciones con permisos
/// </summary>
public class PermisoServicio : IPermisoServicio
{
    private readonly IPermisoRepositorio _repositorio;
    private readonly ILogger<PermisoServicio> _logger;

    /// <summary>
    /// Constructor del servicio
    /// </summary>
    /// <param name="repositorio">Repositorio para acceso a permisos</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public PermisoServicio(
        IPermisoRepositorio repositorio,
        ILogger<PermisoServicio> logger)
    {
        _repositorio = repositorio;
        _logger = logger;
    }

    /// <summary>
    /// Obtiene todos los permisos activos
    /// </summary>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de permisos activos</returns>
    public async Task<IEnumerable<PermisoDto>> ObtenerTodosAsync(CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Obteniendo todos los permisos activos");
        }
        var permisos = await _repositorio.ObtenerTodosActivosAsync(cancellationToken);
        return permisos.Select(MapearADto);
    }

    /// <summary>
    /// Obtiene un permiso por su ID
    /// </summary>
    /// <param name="idPermiso">ID del permiso</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Permiso encontrado o null si no existe</returns>
    public async Task<PermisoDto?> ObtenerPorIdAsync(Guid idPermiso, CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Obteniendo permiso por ID: {IdPermiso}", idPermiso);
        }
        var permiso = await _repositorio.ObtenerPorIdAsync(idPermiso, cancellationToken);
        return permiso == null ? null : MapearADto(permiso);
    }

    /// <summary>
    /// Obtiene permisos por sus IDs
    /// </summary>
    /// <param name="ids">Lista de IDs de permisos</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de permisos encontrados</returns>
    public async Task<IEnumerable<PermisoDto>> ObtenerPorIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            var count = ids.Count();
            _logger.LogInformation("Obteniendo permisos por IDs: {Count} IDs", count);
        }
        var permisos = await _repositorio.ObtenerPorIdsAsync(ids, cancellationToken);
        return permisos.Select(MapearADto);
    }

    /// <summary>
    /// Obtiene permisos por código de recurso
    /// </summary>
    /// <param name="codigoRecurso">Código del recurso</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de permisos del recurso</returns>
    public async Task<IEnumerable<PermisoDto>> ObtenerPorCodigoRecursoAsync(string codigoRecurso, CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Obteniendo permisos por código de recurso: {CodigoRecurso}", codigoRecurso);
        }
        var permisos = await _repositorio.ObtenerPorCodigoRecursoAsync(codigoRecurso, cancellationToken);
        return permisos.Select(MapearADto);
    }

    /// <summary>
    /// Crea un nuevo permiso
    /// </summary>
    /// <param name="dto">Datos del permiso a crear</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la creación</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Permiso creado</returns>
    /// <exception cref="EntidadYaExisteExcepcion">Si ya existe un permiso con el mismo código de recurso y acción</exception>
    public async Task<PermisoDto> CrearAsync(CrearPermisoDto dto, string usuarioAuditoria, CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Creando nuevo permiso: {CodigoRecurso}.{CodigoAccion}", dto.CodigoRecurso, dto.CodigoAccion);
        }

        // Validar que no exista un permiso con el mismo código de recurso y acción
        var existe = await _repositorio.ExistePorCodigoRecursoYAccionAsync(
            dto.CodigoRecurso, 
            dto.CodigoAccion, 
            cancellationToken);

        if (existe)
        {
            throw new EntidadYaExisteExcepcion(
                "Permiso", 
                $"{dto.CodigoRecurso}.{dto.CodigoAccion}");
        }

        var permiso = new Permiso(
            dto.CodigoRecurso,
            dto.NombreRecurso,
            dto.CodigoAccion,
            dto.NombreAccion,
            dto.API,
            dto.DescripcionPermiso,
            dto.SoloRequiereAutenticacion,
            usuarioAuditoria);

        await _repositorio.CrearAsync(permiso, cancellationToken);
        if (_logger.IsEnabled(LogLevel.Information))
        {
            var idPermiso = permiso.IdPermiso;
            _logger.LogInformation("Permiso creado exitosamente: {IdPermiso}", idPermiso);
        }

        return MapearADto(permiso);
    }

    /// <summary>
    /// Actualiza un permiso existente
    /// </summary>
    /// <param name="idPermiso">ID del permiso a actualizar</param>
    /// <param name="dto">Datos actualizados del permiso</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la actualización</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Permiso actualizado</returns>
    /// <exception cref="EntidadNoEncontradaExcepcion">Si el permiso no existe</exception>
    public async Task<PermisoDto> ActualizarAsync(Guid idPermiso, ActualizarPermisoDto dto, string usuarioAuditoria, CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Actualizando permiso: {IdPermiso}", idPermiso);
        }

        var permiso = await _repositorio.ObtenerPorIdAsync(idPermiso, cancellationToken);
        if (permiso == null)
        {
            throw new EntidadNoEncontradaExcepcion("Permiso", idPermiso);
        }

        permiso.Actualizar(
            dto.NombreRecurso,
            dto.NombreAccion,
            dto.API,
            dto.DescripcionPermiso,
            dto.SoloRequiereAutenticacion ?? permiso.SoloRequiereAutenticacion,
            usuarioAuditoria);

        await _repositorio.ActualizarAsync(permiso, cancellationToken);
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Permiso actualizado exitosamente: {IdPermiso}", idPermiso);
        }

        return MapearADto(permiso);
    }

    public async Task EliminarAsync(Guid idPermiso, string usuarioAuditoria, CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Eliminando permiso: {IdPermiso}", idPermiso);
        }

        var permiso = await _repositorio.ObtenerPorIdAsync(idPermiso, cancellationToken);
        if (permiso == null)
        {
            throw new EntidadNoEncontradaExcepcion("Permiso", idPermiso);
        }

        permiso.Eliminar(usuarioAuditoria);
        await _repositorio.ActualizarAsync(permiso, cancellationToken);
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Permiso eliminado exitosamente: {IdPermiso}", idPermiso);
        }
    }

    /// <summary>
    /// Mapea una entidad Permiso a su DTO correspondiente
    /// </summary>
    /// <param name="permiso">Entidad de permiso</param>
    /// <returns>DTO del permiso</returns>
    private static PermisoDto MapearADto(Permiso permiso)
    {
        return new PermisoDto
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
        };
    }
}

