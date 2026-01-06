using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Perfil.Core.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Aplicacion.Servicios;
using SaludSa.Perfil.Core.Dominio.Entidades;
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
        // 1. Validar que IdCompania esté presente en el token
        if (!idCompaniaDelToken.HasValue || idCompaniaDelToken.Value == Guid.Empty)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError("No se encontró IdCompania en el token de autenticación");
            }
            throw new ValidacionDominioExcepcion(
                "El IdCompania es requerido y debe estar presente en el token de autenticación");
        }

        // 2. Obtener perfil existente SIN Include (para evitar tracking de relaciones)
        var perfil = await _repositorio.ObtenerPorIdAsync(
            solicitud.IdPerfil,
            cancellationToken);

        if (perfil == null)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("Perfil no encontrado: {IdPerfil}", solicitud.IdPerfil);
            }
            throw new EntidadNoEncontradaExcepcion("Perfil", solicitud.IdPerfil);
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Actualizando perfil con ID: {IdPerfil}, Codigo: {CodigoPerfil}, IdCompania del token: {IdCompaniaToken}",
                solicitud.IdPerfil,
                perfil.CodigoPerfil,
                idCompaniaDelToken);
        }

        // 3. Validar componentes vía gRPC si hay componentes
        if (solicitud.ComponentesUI.Any())
        {
            var idsComponentes = solicitud.ComponentesUI.Select(c => c.IdComponenteUI).ToList();

            var componentesMenu = await _servicioMenu.ObtenerComponentesPorIdsAsync(
                idsComponentes,
                cancellationToken);

            // Validar que todos existen
            var componentesDict = componentesMenu.ToDictionary(c => c.Id);
            var componentesNoEncontrados = idsComponentes
                .Where(id => !componentesDict.ContainsKey(id))
                .ToList();

            if (componentesNoEncontrados.Any())
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    var componentes = string.Join(", ", componentesNoEncontrados);
                    _logger.LogWarning(
                        "Componentes no encontrados: {Componentes}",
                        componentes);
                }
                throw new ValidacionDominioExcepcion(
                    $"Componentes no encontrados: {string.Join(", ", componentesNoEncontrados)}");
            }

            // Validar visibilidad (si el componente debe estar visible según la solicitud)
            foreach (var componenteSolicitud in solicitud.ComponentesUI)
            {
                var componente = componentesDict[componenteSolicitud.IdComponenteUI];
                if (componenteSolicitud.EsVisible && !componente.EsVisible)
                {
                    if (_logger.IsEnabled(LogLevel.Warning))
                    {
                        var codigo = componente.Codigo;
                        _logger.LogWarning(
                            "El componente {Codigo} no está visible pero se solicitó como visible",
                            codigo);
                    }
                    throw new ValidacionDominioExcepcion(
                        $"El componente {componente.Codigo} no está visible");
                }
            }
        }

        // 4. Actualizar datos básicos del perfil
        perfil.Actualizar(
            solicitud.NombrePerfil, 
            idCompaniaDelToken.Value, 
            solicitud.DescripcionPerfil,
            usuarioAuditoria);

        // 5. Establecer estado activo/inactivo
        if (!solicitud.Activo && perfil.Activo)
        {
            perfil.Eliminar(usuarioAuditoria);
        }
        else if (solicitud.Activo && !perfil.Activo)
        {
            perfil.Reactivar(usuarioAuditoria);
        }

        // 6. Sincronizar componentes UI (solo en memoria)
        // Obtener componentes existentes para la sincronización en memoria
        var perfilConComponentes = await _repositorio.ObtenerPorIdConTodosLosComponentesAsync(
            solicitud.IdPerfil,
            cancellationToken);
        
        var componentesExistentesDict = perfilConComponentes?.PerfilComponentesUI
            .ToDictionary(pc => pc.IdComponenteUI) ?? new Dictionary<Guid, PerfilComponenteUI>();

        var componentesParaSincronizar = solicitud.ComponentesUI
            .Select(c => (c.IdComponenteUI, c.EsVisible))
            .ToList();

        perfil.SincronizarComponentes(
            componentesParaSincronizar,
            componentesExistentesDict,
            usuarioAuditoria);

        // 7. Guardar solo el perfil (sin relaciones)
        await _repositorio.GuardarPerfilAsync(perfil, cancellationToken);

        // 8. Sincronizar componentes UI con la base de datos
        await _repositorio.SincronizarComponentesAsync(perfil, cancellationToken);

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Perfil actualizado exitosamente: {CodigoPerfil} (ID: {IdPerfil}), Componentes sincronizados: {Count}",
                perfil.CodigoPerfil,
                perfil.IdPerfil,
                solicitud.ComponentesUI.Count);
        }

        // 9. Calcular estadísticas (obtener perfil actualizado para estadísticas)
        var perfilActualizado = await _repositorio.ObtenerPorIdConTodosLosComponentesAsync(
            solicitud.IdPerfil,
            cancellationToken);

        var componentesActivosDespues = perfilActualizado?.PerfilComponentesUI.Count(pc => pc.Activo) ?? 0;
        var componentesCreados = solicitud.ComponentesUI
            .Count(c => !componentesExistentesDict.ContainsKey(c.IdComponenteUI));
        var componentesActualizados = solicitud.ComponentesUI
            .Count(c => componentesExistentesDict.ContainsKey(c.IdComponenteUI));

        if (_logger.IsEnabled(LogLevel.Information))
        {
            var creados = componentesCreados;
            var actualizados = componentesActualizados;
            var total = componentesActivosDespues;
            _logger.LogInformation(
                "Estadísticas: Creados={Creados}, Actualizados={Actualizados}, Total activos={Total}",
                creados,
                actualizados,
                total);
        }

        // 10. Retornar respuesta
        return new PerfilActualizadoDto(
            perfil.IdPerfil,
            perfil.CodigoPerfil,
            perfil.NombrePerfil,
            perfil.IdCompania,
            perfil.Activo,
            componentesActivosDespues,
            componentesCreados,
            componentesActualizados
        );
    }
}

