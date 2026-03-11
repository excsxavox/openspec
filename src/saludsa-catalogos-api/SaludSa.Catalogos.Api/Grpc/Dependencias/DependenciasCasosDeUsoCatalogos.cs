using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

namespace SaludSa.Catalogos.Api.Grpc.Dependencias;

/// <summary>
/// Dependencias agrupadas de casos de uso de catálogos para reducir parámetros del constructor
/// </summary>
public class DependenciasCasosDeUsoCatalogos
{
    public IPrecargarCatalogosCasoDeUso PrecargarCatalogos { get; }
    public IObtenerCatalogoPorClaveGrpcCasoDeUso ObtenerCatalogoGrpc { get; }
    public IObtenerCatalogoDetallesCasoDeUso ObtenerCatalogoDetalles { get; }
    public IObtenerCatalogoDetallePorIdCasoDeUso ObtenerCatalogoDetallePorId { get; }
    public IObtenerPlanesConPreciosCasoDeUso ObtenerPlanesConPrecios { get; }
    public IRegistrarPersonaCasoDeUso RegistrarPersona { get; }
    public IRegistrarPropiedadCasoDeUso RegistrarPropiedad { get; }
    public IObtenerPlantillasCertificadoCasoDeUso ObtenerPlantillasCertificado { get; }

    public DependenciasCasosDeUsoCatalogos(
        IPrecargarCatalogosCasoDeUso precargarCatalogos,
        IObtenerCatalogoPorClaveGrpcCasoDeUso obtenerCatalogoGrpc,
        IObtenerCatalogoDetallesCasoDeUso obtenerCatalogoDetalles,
        IObtenerCatalogoDetallePorIdCasoDeUso obtenerCatalogoDetallePorId,
        IObtenerPlanesConPreciosCasoDeUso obtenerPlanesConPrecios,
        IRegistrarPersonaCasoDeUso registrarPersona,
        IRegistrarPropiedadCasoDeUso registrarPropiedad,
        IObtenerPlantillasCertificadoCasoDeUso obtenerPlantillasCertificado)
    {
        PrecargarCatalogos = precargarCatalogos ?? throw new ArgumentNullException(nameof(precargarCatalogos));
        ObtenerCatalogoGrpc = obtenerCatalogoGrpc ?? throw new ArgumentNullException(nameof(obtenerCatalogoGrpc));
        ObtenerCatalogoDetalles = obtenerCatalogoDetalles ?? throw new ArgumentNullException(nameof(obtenerCatalogoDetalles));
        ObtenerCatalogoDetallePorId = obtenerCatalogoDetallePorId ?? throw new ArgumentNullException(nameof(obtenerCatalogoDetallePorId));
        ObtenerPlanesConPrecios = obtenerPlanesConPrecios ?? throw new ArgumentNullException(nameof(obtenerPlanesConPrecios));
        RegistrarPersona = registrarPersona ?? throw new ArgumentNullException(nameof(registrarPersona));
        RegistrarPropiedad = registrarPropiedad ?? throw new ArgumentNullException(nameof(registrarPropiedad));
        ObtenerPlantillasCertificado = obtenerPlantillasCertificado ?? throw new ArgumentNullException(nameof(obtenerPlantillasCertificado));
    }
}
