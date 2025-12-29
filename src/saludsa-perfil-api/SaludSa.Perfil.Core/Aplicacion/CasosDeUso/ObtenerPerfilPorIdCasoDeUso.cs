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
        _logger.LogInformation("Obteniendo perfil por ID: {IdPerfil}", idPerfil);

        // 1. Obtener perfil con relaciones desde repositorio
        var perfil = await _repositorio.ObtenerPorIdConComponentesAsync(idPerfil, cancellationToken);

        if (perfil == null)
        {
            _logger.LogWarning("Perfil no encontrado: {IdPerfil}", idPerfil);
            throw new EntidadNoEncontradaExcepcion("Perfil", idPerfil);
        }

        _logger.LogInformation(
            "Perfil encontrado: {CodigoPerfil} con {Count} componentes asignados",
            perfil.CodigoPerfil,
            perfil.PerfilComponentesUI.Count);

        // 2. Extraer IDs de componentes activos
        var idsComponentes = perfil.PerfilComponentesUI
            .Where(pc => pc.Activo)
            .Select(pc => pc.IdComponenteUI)
            .ToList();

        List<PerfilComponenteUIDto> componentesUI = new();

        // 3. Si hay componentes, obtener datos completos vía gRPC
        if (idsComponentes.Any())
        {
            _logger.LogInformation(
                "Obteniendo datos de {Count} componentes vía gRPC",
                idsComponentes.Count);

            var componentesMenu = await _servicioMenu.ObtenerComponentesPorIdsAsync(
                idsComponentes,
                cancellationToken);

            _logger.LogInformation(
                "Recibidos {Count} componentes desde menu-api",
                componentesMenu.Count);

            // 4. Combinar datos usando el servicio de mapeo
            var relacionesActivas = perfil.PerfilComponentesUI
                .Where(pc => pc.Activo)
                .ToList();

            componentesUI = _servicioMapeo.MapearLista(componentesMenu, relacionesActivas);
        }
        else
        {
            _logger.LogInformation("El perfil {CodigoPerfil} no tiene componentes asignados", perfil.CodigoPerfil);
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

        _logger.LogInformation(
            "Perfil obtenido exitosamente con {Count} componentes UI",
            componentesUI.Count);

        return resultado;
    }
}

