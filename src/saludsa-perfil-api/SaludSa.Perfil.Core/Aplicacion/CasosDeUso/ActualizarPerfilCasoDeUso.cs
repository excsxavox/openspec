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

    private void LogPerfilNoEncontrado(Guid idPerfil)
    {
        if (_logger.IsEnabled(LogLevel.Warning))
        {
            _logger.LogWarning("Perfil no encontrado: {IdPerfil}", idPerfil);
        }
    }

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

    private void LogComponentesNoEncontrados(string componentes)
    {
        if (_logger.IsEnabled(LogLevel.Warning))
        {
            _logger.LogWarning("Componentes no encontrados: {Componentes}", componentes);
        }
    }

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

    private void LogComponenteNoVisible(string codigo)
    {
        if (_logger.IsEnabled(LogLevel.Warning))
        {
            _logger.LogWarning(
                "El componente {Codigo} no está visible pero se solicitó como visible",
                codigo);
        }
    }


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

