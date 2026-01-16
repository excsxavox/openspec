using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Servicios;

/// <summary>
/// Agrupa los casos de uso de catálogos para reducir el número de parámetros en el constructor del controlador
/// Esta clase sigue el patrón de agrupación de dependencias para cumplir con la regla S107 (máximo 7 parámetros)
/// </summary>
public class CatalogoCasosDeUsoAgrupados
{
    public IObtenerCatalogoDinamicoCasoDeUso ObtenerCatalogo { get; }
    public IObtenerEmpresasCasoDeUso ObtenerEmpresas { get; }
    public IObtenerGruposProductoCasoDeUso ObtenerGruposProducto { get; }
    public IObtenerProductosCasoDeUso ObtenerProductos { get; }
    public IObtenerPlanesCasoDeUso ObtenerPlanes { get; }
    public IObtenerPlanesConPreciosCasoDeUso ObtenerPlanesConPrecios { get; }
    public IRegistrarPersonaCasoDeUso RegistrarPersona { get; }
    public IRegistrarPropiedadCasoDeUso RegistrarPropiedad { get; }

    public CatalogoCasosDeUsoAgrupados(
        IObtenerCatalogoDinamicoCasoDeUso obtenerCatalogo,
        IObtenerEmpresasCasoDeUso obtenerEmpresas,
        IObtenerGruposProductoCasoDeUso obtenerGruposProducto,
        IObtenerProductosCasoDeUso obtenerProductos,
        IObtenerPlanesCasoDeUso obtenerPlanes,
        IObtenerPlanesConPreciosCasoDeUso obtenerPlanesConPrecios,
        IRegistrarPersonaCasoDeUso registrarPersona,
        IRegistrarPropiedadCasoDeUso registrarPropiedad)
    {
        ObtenerCatalogo = obtenerCatalogo ?? throw new ArgumentNullException(nameof(obtenerCatalogo));
        ObtenerEmpresas = obtenerEmpresas ?? throw new ArgumentNullException(nameof(obtenerEmpresas));
        ObtenerGruposProducto = obtenerGruposProducto ?? throw new ArgumentNullException(nameof(obtenerGruposProducto));
        ObtenerProductos = obtenerProductos ?? throw new ArgumentNullException(nameof(obtenerProductos));
        ObtenerPlanes = obtenerPlanes ?? throw new ArgumentNullException(nameof(obtenerPlanes));
        ObtenerPlanesConPrecios = obtenerPlanesConPrecios ?? throw new ArgumentNullException(nameof(obtenerPlanesConPrecios));
        RegistrarPersona = registrarPersona ?? throw new ArgumentNullException(nameof(registrarPersona));
        RegistrarPropiedad = registrarPropiedad ?? throw new ArgumentNullException(nameof(registrarPropiedad));
    }
}
