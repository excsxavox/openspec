using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Perfil.Core.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Aplicacion.Servicios;
using SaludSa.Perfil.Core.Puertos;

namespace SaludSa.Perfil.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener un perfil por su ID con todos sus componentes UI relacionados
/// </summary>
public class ObtenerPerfilPorIdCasoDeUso
{
    private readonly IRepositorioPerfil _repositorio;
    private readonly IServicioMenuExterno _servicioMenu;
    private readonly ServicioMapeoPerfilComponente _servicioMapeo;
    private readonly ILogger<ObtenerPerfilPorIdCasoDeUso> _logger;

    /// <summary>
    /// Constructor del caso de uso
    /// </summary>
    /// <param name="repositorio">Repositorio para operaciones de perfil</param>
    /// <param name="servicioMenu">Servicio externo para obtener componentes de menú</param>
    /// <param name="servicioMapeo">Servicio para mapear componentes</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public ObtenerPerfilPorIdCasoDeUso(
        IRepositorioPerfil repositorio,
        IServicioMenuExterno servicioMenu,
        ServicioMapeoPerfilComponente servicioMapeo,
        ILogger<ObtenerPerfilPorIdCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _servicioMenu = servicioMenu ?? throw new ArgumentNullException(nameof(servicioMenu));
        _servicioMapeo = servicioMapeo ?? throw new ArgumentNullException(nameof(servicioMapeo));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la obtención del perfil por ID con sus componentes UI
    /// </summary>
    /// <param name="idPerfil">ID del perfil a obtener</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>DTO completo con perfil y componentes UI relacionados</returns>
    /// <exception cref="EntidadNoEncontradaExcepcion">Si el perfil no existe</exception>
    public async Task<PerfilDetalleCompletoDto> EjecutarAsync(
        Guid idPerfil,
        CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Obteniendo perfil por ID: {IdPerfil}", idPerfil);
        }

        // 1. Obtener perfil con relaciones desde repositorio
        var perfil = await _repositorio.ObtenerPorIdConComponentesAsync(idPerfil, cancellationToken);

        if (perfil == null)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("Perfil no encontrado: {IdPerfil}", idPerfil);
            }
            throw new EntidadNoEncontradaExcepcion("Perfil", idPerfil);
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            var codigoPerfil = perfil.CodigoPerfil;
            var count = perfil.PerfilComponentesUI.Count;
            _logger.LogInformation(
                "Perfil encontrado: {CodigoPerfil} con {Count} componentes asignados",
                codigoPerfil,
                count);
        }

        // 2. Extraer IDs de componentes activos
        var idsComponentes = perfil.PerfilComponentesUI
            .Where(pc => pc.Activo)
            .Select(pc => pc.IdComponenteUI)
            .ToList();

        List<PerfilComponenteUIDto> componentesUI = new();

        // 3. Si hay componentes, obtener datos completos vía gRPC
        if (idsComponentes.Count > 0)
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                var count = idsComponentes.Count;
                _logger.LogInformation(
                    "Obteniendo datos de {Count} componentes vía gRPC",
                    count);
            }

            var componentesMenu = await _servicioMenu.ObtenerComponentesPorIdsAsync(
                idsComponentes,
                cancellationToken);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                var count = componentesMenu.Count;
                _logger.LogInformation(
                    "Recibidos {Count} componentes desde menu-api",
                    count);
            }

            // 4. Combinar datos usando el servicio de mapeo
            var relacionesActivas = perfil.PerfilComponentesUI
                .Where(pc => pc.Activo)
                .ToList();

            componentesUI = _servicioMapeo.MapearLista(componentesMenu, relacionesActivas);
        }
        else
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                var codigoPerfil = perfil.CodigoPerfil;
                _logger.LogInformation("El perfil {CodigoPerfil} no tiene componentes asignados", codigoPerfil);
            }
        }

        // 5. Construir y retornar DTO completo
        var resultado = new PerfilDetalleCompletoDto(
            IdPerfil: perfil.IdPerfil,
            CodigoPerfil: perfil.CodigoPerfil,
            NombrePerfil: perfil.NombrePerfil,
            DescripcionPerfil: perfil.DescripcionPerfil,
            IdCompania: perfil.IdCompania,
            Activo: perfil.Activo,
            ComponentesUI: componentesUI
        );

        if (_logger.IsEnabled(LogLevel.Information))
        {
            var count = componentesUI.Count;
            _logger.LogInformation(
                "Perfil obtenido exitosamente con {Count} componentes UI",
                count);
        }

        return resultado;
    }
}

