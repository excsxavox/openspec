using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Perfil.Core.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Aplicacion.Puertos;
using SaludSa.Perfil.Core.Aplicacion.Servicios;
using SaludSa.Perfil.Core.Puertos;

namespace SaludSa.Perfil.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener un perfil por su ID con todos sus componentes UI relacionados
/// </summary>
public class ObtenerPerfilPorIdCasoDeUso : IObtenerPerfilPorIdCasoDeUso
{
    private readonly IRepositorioPerfil _repositorio;
    private readonly IServicioMenuExterno _servicioMenu;
    private readonly ServicioMapeoPerfilComponente _servicioMapeo;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del caso de uso
    /// </summary>
    /// <param name="repositorio">Repositorio para operaciones de perfil</param>
    /// <param name="servicioMenu">Servicio externo para obtener componentes de menú</param>
    /// <param name="servicioMapeo">Servicio para mapear componentes</param>
    /// <param name="loggerEventGrid">Logger para excepciones</param>
    public ObtenerPerfilPorIdCasoDeUso(
        IRepositorioPerfil repositorio,
        IServicioMenuExterno servicioMenu,
        ServicioMapeoPerfilComponente servicioMapeo,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _servicioMenu = servicioMenu ?? throw new ArgumentNullException(nameof(servicioMenu));
        _servicioMapeo = servicioMapeo ?? throw new ArgumentNullException(nameof(servicioMapeo));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la obtención del perfil por ID con sus componentes UI
    /// </summary>
    /// <param name="idPerfil">ID del perfil a obtener</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>DTO completo con perfil y componentes UI relacionados</returns>
    /// <exception cref="EntidadNoEncontradaException">Si el perfil no existe</exception>
    public async Task<PerfilDetalleCompletoDto> EjecutarAsync(
        Guid idPerfil,
        CancellationToken cancellationToken = default)
    {
        // 1. Obtener perfil con relaciones desde repositorio
        var perfil = await _repositorio.ObtenerPorIdConComponentesAsync(idPerfil, cancellationToken);

        if (perfil == null)
        {
            throw new EntidadNoEncontradaException("Perfil", idPerfil);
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
            var componentesMenu = await _servicioMenu.ObtenerComponentesPorIdsAsync(
                idsComponentes,
                cancellationToken);

            // 4. Combinar datos usando el servicio de mapeo
            var relacionesActivas = perfil.PerfilComponentesUI
                .Where(pc => pc.Activo)
                .ToList();

            componentesUI = _servicioMapeo.MapearLista(componentesMenu, relacionesActivas);
        }

        // 5. Construir y retornar DTO completo
        return new PerfilDetalleCompletoDto(
            IdPerfil: perfil.IdPerfil,
            CodigoPerfil: perfil.CodigoPerfil,
            NombrePerfil: perfil.NombrePerfil,
            DescripcionPerfil: perfil.DescripcionPerfil,
            IdCompania: perfil.IdCompania,
            Activo: perfil.Activo,
            ComponentesUI: componentesUI
        );
    }
}

