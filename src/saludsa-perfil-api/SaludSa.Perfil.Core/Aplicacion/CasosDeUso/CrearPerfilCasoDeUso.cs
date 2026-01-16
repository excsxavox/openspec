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
    /// <exception cref="ValidacionDominioExcepcion">Si hay errores de validación</exception>
    public async Task<PerfilCreadoDto> EjecutarAsync(
        CrearPerfilSolicitud solicitud,
        Guid? idCompaniaDelToken,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            var codigoPerfil = solicitud.CodigoPerfil;
            var idCompaniaSolicitado = solicitud.IdCompania;
            _logger.LogInformation(
                "Creando perfil con código: {CodigoPerfil}, IdCompania solicitado: {IdCompania}, IdCompania del token: {IdCompaniaToken}",
                codigoPerfil,
                idCompaniaSolicitado,
                idCompaniaDelToken);
        }

        // 1. Determinar IdCompania: prioridad al de la solicitud, si no viene usar el del token
        var idCompania = solicitud.IdCompania ?? idCompaniaDelToken;
        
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

        // 2. Validar que no exista un perfil con el mismo código
        if (await _repositorio.ExisteCodigoAsync(solicitud.CodigoPerfil, cancellationToken))
        {
            var codigoDuplicado = solicitud.CodigoPerfil;
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("Intento de crear perfil con código duplicado: {CodigoPerfil}", codigoDuplicado);
            }
            throw new EntidadYaExisteExcepcion("Perfil", $"Ya existe un perfil con el código '{solicitud.CodigoPerfil}'");
        }

        // 3. Validar que no exista un perfil con el mismo nombre para esta compañía
        if (await _repositorio.ExisteNombreAsync(solicitud.NombrePerfil, idCompania.Value, cancellationToken))
        {
            var nombreDuplicado = solicitud.NombrePerfil;
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(
                    "Intento de crear perfil con nombre duplicado: {NombrePerfil} para la compañía {IdCompania}",
                    nombreDuplicado,
                    idCompania.Value);
            }
            throw new EntidadYaExisteExcepcion(
                "Perfil", 
                $"Ya existe un perfil con el nombre '{solicitud.NombrePerfil}' para esta compañía");
        }

        // 4. Validar componentes vía gRPC si hay componentes
        if (solicitud.ComponentesUI.Count > 0)
        {
            var idsComponentes = solicitud.ComponentesUI.Select(c => c.IdComponenteUI).ToList();
            
            if (_logger.IsEnabled(LogLevel.Information))
            {
                var count = idsComponentes.Count;
                _logger.LogInformation(
                    "Validando {Count} componentes vía gRPC",
                    count);
            }

            var componentesMenu = await _servicioMenu.ObtenerComponentesPorIdsAsync(
                idsComponentes,
                cancellationToken);

            // Validar que todos existen
            var componentesDict = componentesMenu.ToDictionary(c => c.Id);
            var componentesNoEncontrados = idsComponentes
                .Where(id => !componentesDict.TryGetValue(id, out _))
                .ToList();

            if (componentesNoEncontrados.Count > 0)
            {
                var componentesStr = string.Join(", ", componentesNoEncontrados);
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning(
                        "Componentes no encontrados: {Componentes}",
                        componentesStr);
                }
                throw new ValidacionDominioExcepcion(
                    $"Componentes no encontrados: {componentesStr}");
            }

            // Validar visibilidad (si el componente debe estar visible según la solicitud)
            foreach (var componenteSolicitud in solicitud.ComponentesUI)
            {
                var componente = componentesDict[componenteSolicitud.IdComponenteUI];
                if (componenteSolicitud.EsVisible && !componente.EsVisible)
                {
                    var codigo = componente.Codigo;
                    if (_logger.IsEnabled(LogLevel.Warning))
                    {
                        _logger.LogWarning(
                            "El componente {Codigo} no está visible pero se solicitó como visible",
                            codigo);
                    }
                    throw new ValidacionDominioExcepcion(
                        $"El componente {codigo} no está visible");
                }
            }

            if (_logger.IsEnabled(LogLevel.Information))
            {
                var count = componentesMenu.Count;
                _logger.LogInformation(
                    "Validación de componentes exitosa. {Count} componentes válidos",
                    count);
            }
        }

        // 5. Crear entidad Perfil
        var perfil = new PerfilEntidad(
            solicitud.CodigoPerfil,
            solicitud.NombrePerfil,
            idCompania.Value,
            solicitud.DescripcionPerfil,
            usuarioAuditoria);

        // 6. Establecer estado activo/inactivo
        if (!solicitud.Activo)
        {
            perfil.Eliminar(usuarioAuditoria); // Esto lo marca como inactivo
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Perfil creado como inactivo");
            }
        }

        // 7. Asignar componentes si hay
        if (solicitud.ComponentesUI.Count > 0)
        {
            var componentesParaAsignar = solicitud.ComponentesUI
                .Select(c => (c.IdComponenteUI, c.EsVisible))
                .ToList();

            perfil.AsignarComponentes(componentesParaAsignar, usuarioAuditoria);
            
            if (_logger.IsEnabled(LogLevel.Information))
            {
                var count = componentesParaAsignar.Count;
                _logger.LogInformation(
                    "Asignados {Count} componentes al perfil",
                    count);
            }
        }

        // 8. Persistir
        var perfilCreado = await _repositorio.CrearAsync(perfil, cancellationToken);

        if (_logger.IsEnabled(LogLevel.Information))
        {
            var codigoPerfil = perfilCreado.CodigoPerfil;
            var idPerfil = perfilCreado.IdPerfil;
            _logger.LogInformation(
                "Perfil creado exitosamente: {CodigoPerfil} con ID {IdPerfil}",
                codigoPerfil,
                idPerfil);
        }

        // 9. Retornar respuesta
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

