using Microsoft.Extensions.Logging;
using System.Linq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Menu.Core.Aplicacion.DTOs;
using SaludSa.Menu.Core.Dominio.Entidades;
using SaludSa.Menu.Core.Puertos.Entrada;
using SaludSa.Menu.Core.Puertos.Salida;

namespace SaludSa.Menu.Core.Aplicacion.Servicios;

/// <summary>
/// Servicio de aplicación para operaciones con relaciones ComponenteUI-Permiso
/// </summary>
public class ComponenteUiPermisoServicio : IComponenteUiPermisoServicio
{
    private readonly IComponenteUiPermisoRepositorio _repositorio;
    private readonly IComponenteUIRepositorio _componenteUIRepositorio;
    private readonly IPermisoRepositorio _permisoRepositorio;
    private readonly ILogger<ComponenteUiPermisoServicio> _logger;

    /// <summary>
    /// Constructor del servicio
    /// </summary>
    /// <param name="repositorio">Repositorio para acceso a relaciones ComponenteUI-Permiso</param>
    /// <param name="componenteUIRepositorio">Repositorio para acceso a componentes UI</param>
    /// <param name="permisoRepositorio">Repositorio para acceso a permisos</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public ComponenteUiPermisoServicio(
        IComponenteUiPermisoRepositorio repositorio,
        IComponenteUIRepositorio componenteUIRepositorio,
        IPermisoRepositorio permisoRepositorio,
        ILogger<ComponenteUiPermisoServicio> logger)
    {
        _repositorio = repositorio;
        _componenteUIRepositorio = componenteUIRepositorio;
        _permisoRepositorio = permisoRepositorio;
        _logger = logger;
    }

    /// <summary>
    /// Obtiene los permisos de un componente UI
    /// </summary>
    /// <param name="idComponenteUI">ID del componente UI</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de permisos del componente</returns>
    /// <exception cref="EntidadNoEncontradaException">Si el componente UI no existe</exception>
    public async Task<IEnumerable<ComponenteUiPermisoDto>> ObtenerPermisosPorComponenteAsync(
        Guid idComponenteUI, 
        CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Obteniendo permisos para componente UI: {IdComponenteUI}", idComponenteUI);
        }

        // Validar que el componente existe
        var componente = await _componenteUIRepositorio.ObtenerPorIdsAsync(
            new[] { idComponenteUI }, 
            cancellationToken);
        
        if (!componente.Any())
        {
            throw new EntidadNoEncontradaException("ComponenteUI", idComponenteUI);
        }

        var relaciones = await _repositorio.ObtenerPorComponenteUIAsync(idComponenteUI, cancellationToken);
        
        return relaciones.Select(r => MapearADto(r));
    }

    /// <summary>
    /// Asigna un permiso a un componente UI. Si la relación ya existe, la actualiza o reactiva según corresponda
    /// </summary>
    /// <param name="idComponenteUI">Identificador único del componente UI</param>
    /// <param name="dto">Datos del permiso a asignar, incluyendo el identificador del permiso y si está permitido</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la asignación</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Relación ComponenteUI-Permiso creada o actualizada</returns>
    /// <exception cref="EntidadNoEncontradaException">Cuando el componente UI o el permiso no existen</exception>
    public async Task<ComponenteUiPermisoDto> AsignarPermisoAsync(
        Guid idComponenteUI, 
        AsignarPermisoAComponenteDto dto, 
        string usuarioAuditoria, 
        CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            var idPermiso = dto.IdPermiso;
            _logger.LogInformation(
                "Asignando permiso {IdPermiso} a componente UI {IdComponenteUI}", 
                idPermiso, 
                idComponenteUI);
        }

        // Validar que el componente existe
        var componente = await _componenteUIRepositorio.ObtenerPorIdsAsync(
            new[] { idComponenteUI }, 
            cancellationToken);
        
        if (!componente.Any())
        {
            throw new EntidadNoEncontradaException("ComponenteUI", idComponenteUI);
        }

        // Validar que el permiso existe
        var permiso = await _permisoRepositorio.ObtenerPorIdAsync(dto.IdPermiso, cancellationToken);
        if (permiso == null)
        {
            throw new EntidadNoEncontradaException("Permiso", dto.IdPermiso);
        }

        // Verificar si ya existe la relación
        var relacionExistente = await _repositorio.ObtenerPorComponenteYPermisoAsync(
            idComponenteUI, 
            dto.IdPermiso, 
            cancellationToken);

        if (relacionExistente != null)
        {
            // Si existe pero está eliminada, reactivarla
            if (!relacionExistente.Activo)
            {
                relacionExistente.Reactivar(usuarioAuditoria);
                relacionExistente.CambiarPermiso(dto.Permitido, usuarioAuditoria);
                await _repositorio.ActualizarAsync(relacionExistente, cancellationToken);
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    _logger.LogInformation("Relación reactivada y actualizada");
                }
                return MapearADto(relacionExistente, permiso);
            }

            // Si ya existe y está activa, actualizar el estado de permitido
            relacionExistente.CambiarPermiso(dto.Permitido, usuarioAuditoria);
            await _repositorio.ActualizarAsync(relacionExistente, cancellationToken);
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Relación existente actualizada");
            }
            return MapearADto(relacionExistente, permiso);
        }

        // Crear nueva relación
        var nuevaRelacion = new ComponenteUiPermiso(
            idComponenteUI,
            dto.IdPermiso,
            dto.Permitido,
            usuarioAuditoria);

        await _repositorio.CrearAsync(nuevaRelacion, cancellationToken);
        if (_logger.IsEnabled(LogLevel.Information))
        {
            var idRelacion = nuevaRelacion.IdComponenteUiPermiso;
            _logger.LogInformation("Nueva relación creada: {IdRelacion}", idRelacion);
        }

        return MapearADto(nuevaRelacion, permiso);
    }

    /// <summary>
    /// Desasigna un permiso de un componente UI (soft delete)
    /// </summary>
    /// <param name="idComponenteUI">ID del componente UI</param>
    /// <param name="idPermiso">ID del permiso a desasignar</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la desasignación</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <exception cref="EntidadNoEncontradaException">Si la relación no existe</exception>
    public async Task DesasignarPermisoAsync(
        Guid idComponenteUI, 
        Guid idPermiso, 
        string usuarioAuditoria, 
        CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Desasignando permiso {IdPermiso} del componente UI {IdComponenteUI}", 
                idPermiso, 
                idComponenteUI);
        }

        var relacion = await _repositorio.ObtenerPorComponenteYPermisoAsync(
            idComponenteUI, 
            idPermiso, 
            cancellationToken);

        if (relacion == null)
        {
            throw new EntidadNoEncontradaException(
                "ComponenteUiPermiso", 
                $"ComponenteUI: {idComponenteUI}, Permiso: {idPermiso}");
        }

        relacion.Eliminar(usuarioAuditoria);
        await _repositorio.ActualizarAsync(relacion, cancellationToken);
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Permiso desasignado exitosamente");
        }
    }

    /// <summary>
    /// Actualiza el estado de permitido de una relación ComponenteUI-Permiso existente
    /// </summary>
    /// <param name="idComponenteUI">Identificador único del componente UI</param>
    /// <param name="idPermiso">Identificador único del permiso</param>
    /// <param name="permitido">Nuevo valor que indica si el permiso está permitido</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la actualización</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Relación ComponenteUI-Permiso actualizada</returns>
    /// <exception cref="EntidadNoEncontradaException">Cuando la relación ComponenteUI-Permiso no existe</exception>
    public async Task<ComponenteUiPermisoDto> ActualizarPermisoAsync(
        Guid idComponenteUI, 
        Guid idPermiso, 
        bool permitido, 
        string usuarioAuditoria, 
        CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Actualizando permiso {IdPermiso} del componente UI {IdComponenteUI} a Permitido={Permitido}", 
                idPermiso, 
                idComponenteUI, 
                permitido);
        }

        var relacion = await _repositorio.ObtenerPorComponenteYPermisoAsync(
            idComponenteUI, 
            idPermiso, 
            cancellationToken);

        if (relacion == null)
        {
            throw new EntidadNoEncontradaException(
                "ComponenteUiPermiso", 
                $"ComponenteUI: {idComponenteUI}, Permiso: {idPermiso}");
        }

        relacion.CambiarPermiso(permitido, usuarioAuditoria);
        await _repositorio.ActualizarAsync(relacion, cancellationToken);

        var permiso = await _permisoRepositorio.ObtenerPorIdAsync(idPermiso, cancellationToken);
        return MapearADto(relacion, permiso!);
    }

    /// <summary>
    /// Mapea una relación ComponenteUiPermiso a su DTO correspondiente
    /// </summary>
    /// <param name="relacion">Relación ComponenteUI-Permiso</param>
    /// <param name="permiso">Permiso relacionado (opcional)</param>
    /// <returns>DTO de la relación</returns>
    private static ComponenteUiPermisoDto MapearADto(ComponenteUiPermiso relacion, Permiso? permiso = null)
    {
        return new ComponenteUiPermisoDto
        {
            IdComponenteUiPermiso = relacion.IdComponenteUiPermiso,
            IdComponenteUI = relacion.IdComponenteUI,
            IdPermiso = relacion.IdPermiso,
            Permitido = relacion.Permitido,
            Activo = relacion.Activo,
            Permiso = permiso != null ? new PermisoDto
            {
                IdPermiso = permiso.IdPermiso,
                CodigoRecurso = permiso.CodigoRecurso,
                NombreRecurso = permiso.NombreRecurso,
                CodigoAccion = permiso.CodigoAccion,
                NombreAccion = permiso.NombreAccion,
                API = permiso.API,
                DescripcionPermiso = permiso.DescripcionPermiso,
                Activo = permiso.Activo
            } : null
        };
    }
}

