using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Perfil.Core.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Aplicacion.Servicios;
using SaludSa.Perfil.Core.Dominio.Entidades;
using SaludSa.Perfil.Core.Dominio.ValueObjects;
using SaludSa.Perfil.Core.Puertos;
using PerfilEntidad = SaludSa.Perfil.Core.Dominio.Entidades.Perfil;

namespace SaludSa.Perfil.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para actualizar un perfil existente con sus componentes UI relacionados
/// </summary>
public class ActualizarPerfilCasoDeUso
{
    private readonly IRepositorioPerfil _repositorio;
    private readonly IServicioMenuExterno _servicioMenu;
    private readonly ILogger<ActualizarPerfilCasoDeUso> _logger;

    /// <summary>
    /// Constructor del caso de uso
    /// </summary>
    /// <param name="repositorio">Repositorio para operaciones de perfil</param>
    /// <param name="servicioMenu">Servicio externo para validar componentes de menú</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public ActualizarPerfilCasoDeUso(
        IRepositorioPerfil repositorio,
        IServicioMenuExterno servicioMenu,
        ILogger<ActualizarPerfilCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _servicioMenu = servicioMenu ?? throw new ArgumentNullException(nameof(servicioMenu));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la actualización del perfil con validaciones y sincronización de componentes
    /// </summary>
    /// <param name="solicitud">Datos del perfil a actualizar</param>
    /// <param name="idCompaniaDelToken">ID de compañía extraído del token JWT (requerido)</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la operación</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>DTO con información del perfil actualizado</returns>
    /// <exception cref="EntidadNoEncontradaExcepcion">Si el perfil no existe</exception>
    /// <exception cref="ValidacionDominioExcepcion">Si hay errores de validación</exception>
    public async Task<PerfilActualizadoDto> EjecutarAsync(
        ActualizarPerfilSolicitud solicitud,
        Guid? idCompaniaDelToken,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        var perfil = await ObtenerYValidarPerfilAsync(solicitud.IdPerfil, cancellationToken);
        
        // Usar el IdCompania del perfil existente para validaciones
        await ValidarNombreDuplicadoAsync(solicitud, perfil.IdCompania, cancellationToken);
        
        await ValidarComponentesAsync(solicitud, cancellationToken);

        // Preparar componentes para sincronización
        var componentesParaSincronizar = solicitud.ComponentesUI
            .Select(c => (c.IdComponenteUI, c.EsVisible))
            .ToList();

        // Actualizar perfil completo en el repositorio (datos básicos, estado y componentes)
        var (perfilActualizado, componentesActivos, componentesCreados, componentesActualizados) = 
            await _repositorio.ActualizarPerfilCompletoAsync(
                solicitud.IdPerfil,
                solicitud.NombrePerfil,
                solicitud.DescripcionPerfil,
                solicitud.Activo,
                componentesParaSincronizar,
                usuarioAuditoria,
                cancellationToken);

        return CrearRespuesta(perfilActualizado, (componentesActivos, componentesCreados, componentesActualizados));
    }

    /// <summary>
    /// Obtiene y valida que el perfil exista
    /// </summary>
    /// <param name="idPerfil">ID del perfil a obtener</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Entidad del perfil encontrado</returns>
    /// <exception cref="EntidadNoEncontradaExcepcion">Si el perfil no existe</exception>
    private async Task<PerfilEntidad> ObtenerYValidarPerfilAsync(
        Guid idPerfil,
        CancellationToken cancellationToken)
    {
        var perfil = await _repositorio.ObtenerPorIdAsync(idPerfil, cancellationToken);

        if (perfil == null)
        {
            LogPerfilNoEncontrado(idPerfil);
            throw new EntidadNoEncontradaExcepcion("Perfil", idPerfil);
        }

        return perfil;
    }

    /// <summary>
    /// Registra un log cuando el perfil no es encontrado
    /// </summary>
    /// <param name="idPerfil">ID del perfil no encontrado</param>
    private void LogPerfilNoEncontrado(Guid idPerfil)
    {
        if (_logger.IsEnabled(LogLevel.Warning))
        {
            _logger.LogWarning("Perfil no encontrado: {IdPerfil}", idPerfil);
        }
    }

    /// <summary>
    /// Valida que no exista otro perfil con el mismo nombre para la compañía
    /// </summary>
    /// <param name="solicitud">Solicitud con los datos del perfil a actualizar</param>
    /// <param name="idCompania">ID de la compañía del perfil</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <exception cref="EntidadYaExisteExcepcion">Si ya existe otro perfil con el mismo nombre</exception>
    private async Task ValidarNombreDuplicadoAsync(
        ActualizarPerfilSolicitud solicitud,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        if (await _repositorio.ExisteNombreParaOtroPerfilAsync(
            solicitud.NombrePerfil,
            idCompania,
            solicitud.IdPerfil,
            cancellationToken))
        {
            LogNombreDuplicado(solicitud.NombrePerfil, idCompania);
            throw new EntidadYaExisteExcepcion(
                "Perfil",
                $"Ya existe otro perfil con el nombre '{solicitud.NombrePerfil}' para esta compañía");
        }
    }

    /// <summary>
    /// Registra un log cuando se intenta actualizar con nombre duplicado
    /// </summary>
    /// <param name="nombrePerfil">Nombre del perfil duplicado</param>
    /// <param name="idCompania">ID de la compañía</param>
    private void LogNombreDuplicado(string nombrePerfil, Guid idCompania)
    {
        if (_logger.IsEnabled(LogLevel.Warning))
        {
            _logger.LogWarning(
                "Intento de actualizar perfil con nombre duplicado: {NombrePerfil} para la compañía {IdCompania}",
                nombrePerfil,
                idCompania);
        }
    }

    /// <summary>
    /// Valida que los componentes UI existan y sean válidos
    /// </summary>
    /// <param name="solicitud">Solicitud con los componentes a validar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <exception cref="ValidacionDominioExcepcion">Si hay componentes inválidos o no visibles</exception>
    private async Task ValidarComponentesAsync(
        ActualizarPerfilSolicitud solicitud,
        CancellationToken cancellationToken)
    {
        if (solicitud.ComponentesUI.Count == 0)
        {
            return;
        }

        var idsComponentes = solicitud.ComponentesUI.Select(c => c.IdComponenteUI).ToList();
        var componentesMenu = await _servicioMenu.ObtenerComponentesPorIdsAsync(
            idsComponentes,
            cancellationToken);

        ValidarComponentesExisten(idsComponentes, componentesMenu);
        ValidarVisibilidadComponentes(solicitud.ComponentesUI, componentesMenu);
    }

    /// <summary>
    /// Valida que todos los componentes especificados existan en el servicio de menú
    /// </summary>
    /// <param name="idsComponentes">Lista de IDs de componentes a validar</param>
    /// <param name="componentesMenu">Lista de componentes obtenidos del servicio de menú</param>
    /// <exception cref="ValidacionDominioExcepcion">Si algún componente no existe</exception>
    private void ValidarComponentesExisten(
        List<Guid> idsComponentes,
        List<ComponenteMenuVO> componentesMenu)
    {
        var componentesDict = componentesMenu.ToDictionary(c => c.Id);
        var componentesNoEncontrados = idsComponentes
            .Where(id => !componentesDict.TryGetValue(id, out _))
            .ToList();

        if (componentesNoEncontrados.Count > 0)
        {
            var componentes = string.Join(", ", componentesNoEncontrados);
            LogComponentesNoEncontrados(componentes);
            throw new ValidacionDominioExcepcion($"Componentes no encontrados: {componentes}");
        }
    }

    /// <summary>
    /// Registra un log cuando componentes no son encontrados
    /// </summary>
    /// <param name="componentes">Lista de componentes no encontrados</param>
    private void LogComponentesNoEncontrados(string componentes)
    {
        if (_logger.IsEnabled(LogLevel.Warning))
        {
            _logger.LogWarning("Componentes no encontrados: {Componentes}", componentes);
        }
    }

    /// <summary>
    /// Valida que los componentes marcados como visibles en el perfil también sean visibles globalmente
    /// </summary>
    /// <param name="componentesSolicitud">Componentes de la solicitud con su visibilidad</param>
    /// <param name="componentesMenu">Componentes obtenidos del servicio de menú</param>
    /// <exception cref="ValidacionDominioExcepcion">Si un componente no visible se marca como visible</exception>
    private void ValidarVisibilidadComponentes(
        List<ComponenteUICrearDto> componentesSolicitud,
        List<ComponenteMenuVO> componentesMenu)
    {
        var componentesDict = componentesMenu.ToDictionary(c => c.Id);

        foreach (var componenteSolicitud in componentesSolicitud)
        {
            var componente = componentesDict[componenteSolicitud.IdComponenteUI];
            if (componenteSolicitud.EsVisible && !componente.EsVisible)
            {
                LogComponenteNoVisible(componente.Codigo);
                throw new ValidacionDominioExcepcion(
                    $"El componente {componente.Codigo} no está visible");
            }
        }
    }

    /// <summary>
    /// Registra un log cuando un componente no visible se solicita como visible
    /// </summary>
    /// <param name="codigo">Código del componente</param>
    private void LogComponenteNoVisible(string codigo)
    {
        if (_logger.IsEnabled(LogLevel.Warning))
        {
            _logger.LogWarning(
                "El componente {Codigo} no está visible pero se solicitó como visible",
                codigo);
        }
    }

    /// <summary>
    /// Crea el DTO de respuesta con el perfil actualizado y estadísticas de componentes
    /// </summary>
    /// <param name="perfil">Perfil actualizado</param>
    /// <param name="estadisticas">Estadísticas de componentes (activos, creados, actualizados)</param>
    /// <returns>DTO con la información del perfil actualizado</returns>
    private static PerfilActualizadoDto CrearRespuesta(
        PerfilEntidad perfil,
        (int componentesActivos, int componentesCreados, int componentesActualizados) estadisticas)
    {
        return new PerfilActualizadoDto(
            perfil.IdPerfil,
            perfil.CodigoPerfil,
            perfil.NombrePerfil,
            perfil.IdCompania,
            perfil.Activo,
            estadisticas.componentesActivos,
            estadisticas.componentesCreados,
            estadisticas.componentesActualizados
        );
    }
}

