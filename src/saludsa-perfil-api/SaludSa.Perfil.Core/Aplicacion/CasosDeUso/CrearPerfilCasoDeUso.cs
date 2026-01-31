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

    /// <summary>
    /// Constructor del caso de uso
    /// </summary>
    /// <param name="repositorio">Repositorio para operaciones de perfil</param>
    /// <param name="servicioMenu">Servicio externo para validar componentes de menú</param>
    /// <param name="logger">Logger para registro de eventos</param>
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

    /// <summary>
    /// Registra el inicio de la creación de un perfil
    /// </summary>
    /// <param name="solicitud">Solicitud con los datos del perfil</param>
    /// <param name="idCompaniaDelToken">ID de compañía del token JWT</param>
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

    /// <summary>
    /// Determina el ID de compañía a usar, priorizando el de la solicitud sobre el del token
    /// </summary>
    /// <param name="idCompaniaSolicitud">ID de compañía de la solicitud (opcional)</param>
    /// <param name="idCompaniaDelToken">ID de compañía del token JWT (opcional)</param>
    /// <returns>ID de compañía determinado</returns>
    /// <exception cref="ValidacionDominioExcepcion">Si no se puede determinar el ID de compañía</exception>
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

    /// <summary>
    /// Valida que no existan duplicados de código o nombre para la compañía
    /// </summary>
    /// <param name="solicitud">Solicitud con los datos del perfil</param>
    /// <param name="idCompania">ID de la compañía</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <exception cref="EntidadYaExisteExcepcion">Si ya existe un perfil con el mismo código o nombre</exception>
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

    /// <summary>
    /// Registra un log cuando se intenta crear un perfil con código duplicado
    /// </summary>
    /// <param name="codigoPerfil">Código del perfil duplicado</param>
    private void LogCodigoDuplicado(string codigoPerfil)
    {
        if (_logger.IsEnabled(LogLevel.Warning))
        {
            _logger.LogWarning("Intento de crear perfil con código duplicado: {CodigoPerfil}", codigoPerfil);
        }
    }

    /// <summary>
    /// Registra un log cuando se intenta crear un perfil con nombre duplicado
    /// </summary>
    /// <param name="nombrePerfil">Nombre del perfil duplicado</param>
    /// <param name="idCompania">ID de la compañía</param>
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

    /// <summary>
    /// Valida que los componentes UI existan y sean válidos
    /// </summary>
    /// <param name="solicitud">Solicitud con los componentes a validar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <exception cref="ValidacionDominioExcepcion">Si hay componentes inválidos o no visibles</exception>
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

    /// <summary>
    /// Registra un log cuando componentes no son encontrados
    /// </summary>
    /// <param name="componentesStr">Lista de componentes no encontrados</param>
    private void LogComponentesNoEncontrados(string componentesStr)
    {
        if (_logger.IsEnabled(LogLevel.Warning))
        {
            _logger.LogWarning("Componentes no encontrados: {Componentes}", componentesStr);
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
    /// Registra el éxito de la validación de componentes
    /// </summary>
    /// <param name="count">Cantidad de componentes válidos</param>
    private void LogValidacionComponentesExitosa(int count)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Validación de componentes exitosa. {Count} componentes válidos",
                count);
        }
    }

    /// <summary>
    /// Crea la entidad de perfil desde la solicitud
    /// </summary>
    /// <param name="solicitud">Solicitud con los datos del perfil</param>
    /// <param name="idCompania">ID de la compañía</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la operación</param>
    /// <returns>Entidad de perfil creada</returns>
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

    /// <summary>
    /// Registra un log cuando se asignan componentes al perfil
    /// </summary>
    /// <param name="count">Cantidad de componentes asignados</param>
    private void LogComponentesAsignados(int count)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Asignados {Count} componentes al perfil", count);
        }
    }

    /// <summary>
    /// Registra un log cuando el perfil es creado exitosamente
    /// </summary>
    /// <param name="perfilCreado">Perfil creado</param>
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

    /// <summary>
    /// Crea el DTO de respuesta con el perfil creado
    /// </summary>
    /// <param name="perfilCreado">Perfil creado</param>
    /// <returns>DTO con la información del perfil creado</returns>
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

