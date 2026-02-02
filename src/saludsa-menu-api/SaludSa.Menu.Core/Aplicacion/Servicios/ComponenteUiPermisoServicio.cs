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
        
        if (componente.Count() == 0)
        {
            throw new EntidadNoEncontradaExcepcion("ComponenteUI", idComponenteUI);
        }

        var relaciones = await _repositorio.ObtenerPorComponenteUIAsync(idComponenteUI, cancellationToken);
        
        return relaciones.Select(r => MapearADto(r));
    }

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
        
        if (componente.Count() == 0)
        {
            throw new EntidadNoEncontradaExcepcion("ComponenteUI", idComponenteUI);
        }

        // Validar que el permiso existe
        var permiso = await _permisoRepositorio.ObtenerPorIdAsync(dto.IdPermiso, cancellationToken);
        if (permiso == null)
        {
            throw new EntidadNoEncontradaExcepcion("Permiso", dto.IdPermiso);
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
            throw new EntidadNoEncontradaExcepcion(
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
            throw new EntidadNoEncontradaExcepcion(
                "ComponenteUiPermiso", 
                $"ComponenteUI: {idComponenteUI}, Permiso: {idPermiso}");
        }

        relacion.CambiarPermiso(permitido, usuarioAuditoria);
        await _repositorio.ActualizarAsync(relacion, cancellationToken);

        var permiso = await _permisoRepositorio.ObtenerPorIdAsync(idPermiso, cancellationToken);
        return MapearADto(relacion, permiso!);
    }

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

