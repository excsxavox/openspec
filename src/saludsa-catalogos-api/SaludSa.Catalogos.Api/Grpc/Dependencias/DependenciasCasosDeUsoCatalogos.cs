using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

namespace SaludSa.Catalogos.Api.Grpc.Dependencias;

/// <summary>
/// Agrupa los casos de uso de consulta por detalle de catálogo para reducir parámetros del constructor.
/// </summary>
public class DependenciasCatalogosDetalle
{
    /// <summary>Obtiene los detalles de un catálogo por clave/código.</summary>
    public IObtenerCatalogoDetallesCasoDeUso ObtenerCatalogoDetalles { get; }
    /// <summary>Obtiene un detalle de catálogo por IdCatalogoDetalles.</summary>
    public IObtenerCatalogoDetallePorIdCasoDeUso ObtenerCatalogoDetallePorId { get; }

    /// <summary>
    /// Inicializa una nueva instancia de <see cref="DependenciasCatalogosDetalle"/>.
    /// </summary>
    public DependenciasCatalogosDetalle(
        IObtenerCatalogoDetallesCasoDeUso obtenerCatalogoDetalles,
        IObtenerCatalogoDetallePorIdCasoDeUso obtenerCatalogoDetallePorId)
    {
        ObtenerCatalogoDetalles = obtenerCatalogoDetalles ?? throw new ArgumentNullException(nameof(obtenerCatalogoDetalles));
        ObtenerCatalogoDetallePorId = obtenerCatalogoDetallePorId ?? throw new ArgumentNullException(nameof(obtenerCatalogoDetallePorId));
    }
}

/// <summary>
/// Dependencias agrupadas de casos de uso de catálogos para reducir parámetros del constructor.
/// </summary>
public class DependenciasCasosDeUsoCatalogos
{
    public IPrecargarCatalogosCasoDeUso PrecargarCatalogos { get; }
    public IObtenerCatalogoPorClaveGrpcCasoDeUso ObtenerCatalogoGrpc { get; }
    /// <inheritdoc cref="DependenciasCatalogosDetalle.ObtenerCatalogoDetalles"/>
    public IObtenerCatalogoDetallesCasoDeUso ObtenerCatalogoDetalles => _catalogosDetalle.ObtenerCatalogoDetalles;
    /// <inheritdoc cref="DependenciasCatalogosDetalle.ObtenerCatalogoDetallePorId"/>
    public IObtenerCatalogoDetallePorIdCasoDeUso ObtenerCatalogoDetallePorId => _catalogosDetalle.ObtenerCatalogoDetallePorId;
    public IObtenerPlanesConPreciosCasoDeUso ObtenerPlanesConPrecios { get; }
    public IRegistrarPersonaCasoDeUso RegistrarPersona { get; }
    public IRegistrarPropiedadCasoDeUso RegistrarPropiedad { get; }
    public IObtenerPlantillasCertificadoCasoDeUso ObtenerPlantillasCertificado { get; }

    private readonly DependenciasCatalogosDetalle _catalogosDetalle;

    /// <summary>
    /// Inicializa una nueva instancia de <see cref="DependenciasCasosDeUsoCatalogos"/>.
    /// </summary>
    public DependenciasCasosDeUsoCatalogos(
        IPrecargarCatalogosCasoDeUso precargarCatalogos,
        IObtenerCatalogoPorClaveGrpcCasoDeUso obtenerCatalogoGrpc,
        DependenciasCatalogosDetalle catalogosDetalle,
        IObtenerPlanesConPreciosCasoDeUso obtenerPlanesConPrecios,
        IRegistrarPersonaCasoDeUso registrarPersona,
        IRegistrarPropiedadCasoDeUso registrarPropiedad,
        IObtenerPlantillasCertificadoCasoDeUso obtenerPlantillasCertificado)
    {
        _catalogosDetalle = catalogosDetalle ?? throw new ArgumentNullException(nameof(catalogosDetalle));
        PrecargarCatalogos = precargarCatalogos ?? throw new ArgumentNullException(nameof(precargarCatalogos));
        ObtenerCatalogoGrpc = obtenerCatalogoGrpc ?? throw new ArgumentNullException(nameof(obtenerCatalogoGrpc));
        ObtenerPlanesConPrecios = obtenerPlanesConPrecios ?? throw new ArgumentNullException(nameof(obtenerPlanesConPrecios));
        RegistrarPersona = registrarPersona ?? throw new ArgumentNullException(nameof(registrarPersona));
        RegistrarPropiedad = registrarPropiedad ?? throw new ArgumentNullException(nameof(registrarPropiedad));
        ObtenerPlantillasCertificado = obtenerPlantillasCertificado ?? throw new ArgumentNullException(nameof(obtenerPlantillasCertificado));
    }
}
