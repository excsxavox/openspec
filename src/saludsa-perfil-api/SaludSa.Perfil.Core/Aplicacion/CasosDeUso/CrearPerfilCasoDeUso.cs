using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Perfil.Core.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Aplicacion.Puertos;
using SaludSa.Perfil.Core.Aplicacion.Servicios;
using SaludSa.Perfil.Core.Dominio.ValueObjects;
using SaludSa.Perfil.Core.Puertos;
using PerfilEntidad = SaludSa.Perfil.Core.Dominio.Entidades.Perfil;

namespace SaludSa.Perfil.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para crear un nuevo perfil con sus componentes UI relacionados
/// </summary>
public class CrearPerfilCasoDeUso : ICrearPerfilCasoDeUso
{
    private readonly IRepositorioPerfil _repositorio;
    private readonly IServicioMenuExterno _servicioMenu;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del caso de uso
    /// </summary>
    /// <param name="repositorio">Repositorio para operaciones de perfil</param>
    /// <param name="servicioMenu">Servicio externo para validar componentes de menú</param>
    /// <param name="loggerEventGrid">Logger para excepciones</param>
    public CrearPerfilCasoDeUso(
        IRepositorioPerfil repositorio,
        IServicioMenuExterno servicioMenu,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _servicioMenu = servicioMenu ?? throw new ArgumentNullException(nameof(servicioMenu));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la creación del perfil con validaciones y asignación de componentes
    /// </summary>
    /// <param name="solicitud">Datos del perfil a crear</param>
    /// <param name="idCompaniaDelToken">ID de compañía extraído del token JWT (puede ser null)</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la operación</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>DTO con información del perfil creado</returns>
    /// <exception cref="ValidacionDominioException">Si hay errores de validación</exception>
    public async Task<PerfilCreadoDto> EjecutarAsync(
        CrearPerfilSolicitud solicitud,
        Guid? idCompaniaDelToken,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        var idCompania = DeterminarIdCompania(solicitud.IdCompania, idCompaniaDelToken);
        await ValidarDuplicadosAsync(solicitud, idCompania, cancellationToken);
        await ValidarComponentesAsync(solicitud, cancellationToken);

        var perfil = CrearEntidadPerfil(solicitud, idCompania, usuarioAuditoria);
        AsignarComponentesAlPerfil(perfil, solicitud, usuarioAuditoria);

        var perfilCreado = await _repositorio.CrearAsync(perfil, cancellationToken);
        return CrearRespuesta(perfilCreado);
    }

    /// <summary>
    /// Determina el ID de compañía a usar, priorizando el de la solicitud sobre el del token
    /// </summary>
    /// <param name="idCompaniaSolicitud">ID de compañía de la solicitud (opcional)</param>
    /// <param name="idCompaniaDelToken">ID de compañía del token JWT (opcional)</param>
    /// <returns>ID de compañía determinado</returns>
    /// <exception cref="ValidacionDominioException">Si no se puede determinar el ID de compañía</exception>
    private Guid DeterminarIdCompania(Guid? idCompaniaSolicitud, Guid? idCompaniaDelToken)
    {
        var idCompania = idCompaniaSolicitud ?? idCompaniaDelToken;
        
        if (!idCompania.HasValue || idCompania.Value == Guid.Empty)
        {
            throw new ValidacionDominioException(
                "El IdCompania es requerido. Debe proporcionarse en la solicitud o estar presente en el token de autenticación");
        }

        return idCompania.Value;
    }

    /// <summary>
    /// Valida que no existan duplicados de código o nombre para la compañía
    /// </summary>
    /// <param name="solicitud">Solicitud con los datos del perfil</param>
    /// <param name="idCompania">ID de la compañía</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <exception cref="EntidadYaExisteException">Si ya existe un perfil con el mismo código o nombre</exception>
    private async Task ValidarDuplicadosAsync(
        CrearPerfilSolicitud solicitud,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        if (await _repositorio.ExisteCodigoAsync(solicitud.CodigoPerfil, cancellationToken))
        {
            throw new EntidadYaExisteException(
                "Perfil", 
                $"Ya existe un perfil con el código '{solicitud.CodigoPerfil}'");
        }

        if (await _repositorio.ExisteNombreAsync(solicitud.NombrePerfil, idCompania, cancellationToken))
        {
            throw new EntidadYaExisteException(
                "Perfil", 
                $"Ya existe un perfil con el nombre '{solicitud.NombrePerfil}' para esta compañía");
        }
    }

    /// <summary>
    /// Valida que los componentes UI existan y sean válidos
    /// </summary>
    /// <param name="solicitud">Solicitud con los componentes a validar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <exception cref="ValidacionDominioException">Si hay componentes inválidos o no visibles</exception>
    private async Task ValidarComponentesAsync(
        CrearPerfilSolicitud solicitud,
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
            var componentesStr = string.Join(", ", componentesNoEncontrados);
            throw new ValidacionDominioException($"Componentes no encontrados: {componentesStr}");
        }
    }

    /// <summary>
    /// Valida que los componentes marcados como visibles en el perfil también sean visibles globalmente
    /// </summary>
    /// <param name="componentesSolicitud">Componentes de la solicitud con su visibilidad</param>
    /// <param name="componentesMenu">Componentes obtenidos del servicio de menú</param>
    /// <exception cref="ValidacionDominioException">Si un componente no visible se marca como visible</exception>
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
                throw new ValidacionDominioException(
                    $"El componente {componente.Codigo} no está visible");
            }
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
        }

        return perfil;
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

