using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Perfil.Core.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Aplicacion.Servicios;
using SaludSa.Perfil.Core.Dominio.ValueObjects;
using SaludSa.Perfil.Core.Puertos;
using PerfilEntidad = SaludSa.Perfil.Core.Dominio.Entidades.Perfil;

namespace SaludSa.Perfil.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para crear un nuevo perfil con sus componentes UI relacionados
/// </summary>
public class CrearPerfilCasoDeUso
{
    private readonly IRepositorioPerfil _repositorio;
    private readonly IServicioMenuExterno _servicioMenu;
    private readonly ILogger<CrearPerfilCasoDeUso> _logger;

    public CrearPerfilCasoDeUso(
        IRepositorioPerfil repositorio,
        IServicioMenuExterno servicioMenu,
        ILogger<CrearPerfilCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _servicioMenu = servicioMenu ?? throw new ArgumentNullException(nameof(servicioMenu));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la creación del perfil con validaciones y asignación de componentes
    /// </summary>
    /// <param name="solicitud">Datos del perfil a crear</param>
    /// <param name="idCompaniaDelToken">ID de compañía extraído del token JWT (puede ser null)</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la operación</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>DTO con información del perfil creado</returns>
    /// <exception cref="ValidacionDominioExcepcion">Si hay errores de validación</exception>
    public async Task<PerfilCreadoDto> EjecutarAsync(
        CrearPerfilSolicitud solicitud,
        Guid? idCompaniaDelToken,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        LogInicioCreacion(solicitud, idCompaniaDelToken);

        var idCompania = DeterminarIdCompania(solicitud.IdCompania, idCompaniaDelToken);
        
        await ValidarDuplicadosAsync(solicitud, idCompania, cancellationToken);
        
        await ValidarComponentesAsync(solicitud, cancellationToken);

        var perfil = CrearEntidadPerfil(solicitud, idCompania, usuarioAuditoria);
        
        AsignarComponentesAlPerfil(perfil, solicitud, usuarioAuditoria);

        var perfilCreado = await _repositorio.CrearAsync(perfil, cancellationToken);

        LogPerfilCreado(perfilCreado);

        return CrearRespuesta(perfilCreado);
    }

    private void LogInicioCreacion(CrearPerfilSolicitud solicitud, Guid? idCompaniaDelToken)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Creando perfil con código: {CodigoPerfil}, IdCompania solicitado: {IdCompania}, IdCompania del token: {IdCompaniaToken}",
                solicitud.CodigoPerfil,
                solicitud.IdCompania,
                idCompaniaDelToken);
        }
    }

    private Guid DeterminarIdCompania(Guid? idCompaniaSolicitud, Guid? idCompaniaDelToken)
    {
        var idCompania = idCompaniaSolicitud ?? idCompaniaDelToken;
        
        if (!idCompania.HasValue || idCompania.Value == Guid.Empty)
        {
            _logger.LogError("No se pudo determinar IdCompania: ni en solicitud ni en token");
            throw new ValidacionDominioExcepcion(
                "El IdCompania es requerido. Debe proporcionarse en la solicitud o estar presente en el token de autenticación");
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Usando IdCompania: {IdCompania}", idCompania.Value);
        }

        return idCompania.Value;
    }

    private async Task ValidarDuplicadosAsync(
        CrearPerfilSolicitud solicitud,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        if (await _repositorio.ExisteCodigoAsync(solicitud.CodigoPerfil, cancellationToken))
        {
            LogCodigoDuplicado(solicitud.CodigoPerfil);
            throw new EntidadYaExisteExcepcion(
                "Perfil", 
                $"Ya existe un perfil con el código '{solicitud.CodigoPerfil}'");
        }

        if (await _repositorio.ExisteNombreAsync(solicitud.NombrePerfil, idCompania, cancellationToken))
        {
            LogNombreDuplicado(solicitud.NombrePerfil, idCompania);
            throw new EntidadYaExisteExcepcion(
                "Perfil", 
                $"Ya existe un perfil con el nombre '{solicitud.NombrePerfil}' para esta compañía");
        }
    }

    private void LogCodigoDuplicado(string codigoPerfil)
    {
        if (_logger.IsEnabled(LogLevel.Warning))
        {
            _logger.LogWarning("Intento de crear perfil con código duplicado: {CodigoPerfil}", codigoPerfil);
        }
    }

    private void LogNombreDuplicado(string nombrePerfil, Guid idCompania)
    {
        if (_logger.IsEnabled(LogLevel.Warning))
        {
            _logger.LogWarning(
                "Intento de crear perfil con nombre duplicado: {NombrePerfil} para la compañía {IdCompania}",
                nombrePerfil,
                idCompania);
        }
    }

    private async Task ValidarComponentesAsync(
        CrearPerfilSolicitud solicitud,
        CancellationToken cancellationToken)
    {
        if (solicitud.ComponentesUI.Count == 0)
        {
            return;
        }

        var idsComponentes = solicitud.ComponentesUI.Select(c => c.IdComponenteUI).ToList();
        LogInicioValidacionComponentes(idsComponentes.Count);

        var componentesMenu = await _servicioMenu.ObtenerComponentesPorIdsAsync(
            idsComponentes,
            cancellationToken);

        ValidarComponentesExisten(idsComponentes, componentesMenu);
        ValidarVisibilidadComponentes(solicitud.ComponentesUI, componentesMenu);

        LogValidacionComponentesExitosa(componentesMenu.Count);
    }

    private void LogInicioValidacionComponentes(int count)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Validando {Count} componentes vía gRPC", count);
        }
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
            var componentesStr = string.Join(", ", componentesNoEncontrados);
            LogComponentesNoEncontrados(componentesStr);
            throw new ValidacionDominioExcepcion($"Componentes no encontrados: {componentesStr}");
        }
    }

    private void LogComponentesNoEncontrados(string componentesStr)
    {
        if (_logger.IsEnabled(LogLevel.Warning))
        {
            _logger.LogWarning("Componentes no encontrados: {Componentes}", componentesStr);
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

    private void LogValidacionComponentesExitosa(int count)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Validación de componentes exitosa. {Count} componentes válidos",
                count);
        }
    }

    private PerfilEntidad CrearEntidadPerfil(
        CrearPerfilSolicitud solicitud,
        Guid idCompania,
        string usuarioAuditoria)
    {
        var perfil = new PerfilEntidad(
            solicitud.CodigoPerfil,
            solicitud.NombrePerfil,
            idCompania,
            solicitud.DescripcionPerfil,
            usuarioAuditoria);

        if (!solicitud.Activo)
        {
            perfil.Eliminar(usuarioAuditoria);
            LogPerfilInactivo();
        }

        return perfil;
    }

    private void LogPerfilInactivo()
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Perfil creado como inactivo");
        }
    }

    private void AsignarComponentesAlPerfil(
        PerfilEntidad perfil,
        CrearPerfilSolicitud solicitud,
        string usuarioAuditoria)
    {
        if (solicitud.ComponentesUI.Count == 0)
        {
            return;
        }

        var componentesParaAsignar = solicitud.ComponentesUI
            .Select(c => (c.IdComponenteUI, c.EsVisible))
            .ToList();

        perfil.AsignarComponentes(componentesParaAsignar, usuarioAuditoria);
        
        LogComponentesAsignados(componentesParaAsignar.Count);
    }

    private void LogComponentesAsignados(int count)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Asignados {Count} componentes al perfil", count);
        }
    }

    private void LogPerfilCreado(PerfilEntidad perfilCreado)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Perfil creado exitosamente: {CodigoPerfil} con ID {IdPerfil}",
                perfilCreado.CodigoPerfil,
                perfilCreado.IdPerfil);
        }
    }

    private static PerfilCreadoDto CrearRespuesta(PerfilEntidad perfilCreado)
    {
        return new PerfilCreadoDto(
            perfilCreado.IdPerfil,
            perfilCreado.CodigoPerfil,
            perfilCreado.NombrePerfil,
            perfilCreado.IdCompania,
            perfilCreado.Activo,
            perfilCreado.PerfilComponentesUI.Count
        );
    }
}

