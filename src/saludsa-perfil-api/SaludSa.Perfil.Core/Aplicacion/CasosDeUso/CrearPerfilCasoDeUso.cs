using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Perfil.Core.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Aplicacion.Servicios;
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
    /// <exception cref="EntidadYaExisteExcepcion">Si el código de perfil ya existe</exception>
    /// <exception cref="ValidacionDominioExcepcion">Si hay errores de validación</exception>
    public async Task<PerfilCreadoDto> EjecutarAsync(
        CrearPerfilSolicitud solicitud,
        Guid? idCompaniaDelToken,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Creando perfil con código: {CodigoPerfil}, IdCompania solicitado: {IdCompania}, IdCompania del token: {IdCompaniaToken}",
            solicitud.CodigoPerfil,
            solicitud.IdCompania,
            idCompaniaDelToken);

        // 1. Determinar IdCompania: prioridad al de la solicitud, si no viene usar el del token
        var idCompania = solicitud.IdCompania ?? idCompaniaDelToken;
        
        if (!idCompania.HasValue || idCompania.Value == Guid.Empty)
        {
            _logger.LogError("No se pudo determinar IdCompania: ni en solicitud ni en token");
            throw new ValidacionDominioExcepcion(
                "El IdCompania es requerido. Debe proporcionarse en la solicitud o estar presente en el token de autenticación");
        }

        _logger.LogInformation("Usando IdCompania: {IdCompania}", idCompania.Value);

        // 2. Validar código único
        if (await _repositorio.ExisteCodigoAsync(solicitud.CodigoPerfil, cancellationToken))
        {
            _logger.LogWarning("Intento de crear perfil con código duplicado: {CodigoPerfil}", solicitud.CodigoPerfil);
            throw new EntidadYaExisteExcepcion("Perfil", solicitud.CodigoPerfil);
        }

        // 3. Validar componentes vía gRPC si hay componentes
        if (solicitud.ComponentesUI.Any())
        {
            var idsComponentes = solicitud.ComponentesUI.Select(c => c.IdComponenteUI).ToList();
            
            _logger.LogInformation(
                "Validando {Count} componentes vía gRPC",
                idsComponentes.Count);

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
                _logger.LogWarning(
                    "Componentes no encontrados: {Componentes}",
                    string.Join(", ", componentesNoEncontrados));
                throw new ValidacionDominioExcepcion(
                    $"Componentes no encontrados: {string.Join(", ", componentesNoEncontrados)}");
            }

            // Validar visibilidad (si el componente debe estar visible según la solicitud)
            foreach (var componenteSolicitud in solicitud.ComponentesUI)
            {
                var componente = componentesDict[componenteSolicitud.IdComponenteUI];
                if (componenteSolicitud.EsVisible && !componente.EsVisible)
                {
                    _logger.LogWarning(
                        "El componente {Codigo} no está visible pero se solicitó como visible",
                        componente.Codigo);
                    throw new ValidacionDominioExcepcion(
                        $"El componente {componente.Codigo} no está visible");
                }
            }

            _logger.LogInformation(
                "Validación de componentes exitosa. {Count} componentes válidos",
                componentesMenu.Count);
        }

        // 4. Crear entidad Perfil
        var perfil = new PerfilEntidad(
            solicitud.CodigoPerfil,
            solicitud.NombrePerfil,
            idCompania.Value,
            solicitud.DescripcionPerfil,
            usuarioAuditoria);

        // 5. Establecer estado activo/inactivo
        if (!solicitud.Activo)
        {
            perfil.Eliminar(usuarioAuditoria); // Esto lo marca como inactivo
            _logger.LogInformation("Perfil creado como inactivo");
        }

        // 6. Asignar componentes si hay
        if (solicitud.ComponentesUI.Any())
        {
            var componentesParaAsignar = solicitud.ComponentesUI
                .Select(c => (c.IdComponenteUI, c.EsVisible))
                .ToList();

            perfil.AsignarComponentes(componentesParaAsignar, usuarioAuditoria);
            
            _logger.LogInformation(
                "Asignados {Count} componentes al perfil",
                componentesParaAsignar.Count);
        }

        // 7. Persistir
        var perfilCreado = await _repositorio.CrearAsync(perfil, cancellationToken);

        _logger.LogInformation(
            "Perfil creado exitosamente: {CodigoPerfil} con ID {IdPerfil}",
            perfilCreado.CodigoPerfil,
            perfilCreado.IdPerfil);

        // 8. Retornar respuesta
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

