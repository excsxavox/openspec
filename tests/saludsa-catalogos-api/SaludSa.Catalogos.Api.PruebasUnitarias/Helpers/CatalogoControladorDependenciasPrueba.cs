using Moq;
using SaludSa.Catalogos.Api.PuntosFinales.Catalogo.v1;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Servicios;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Catalogos.Api.PruebasUnitarias.Helpers;

/// <summary>
/// Construye dependencias mockeadas para probar <see cref="CatalogoControlador"/> sin duplicar registro DI.
/// </summary>
public sealed class CatalogoControladorDependenciasPrueba
{
    /// <summary>Obtiene o establece el mock del caso de uso de catálogo dinámico.</summary>
    public Mock<IObtenerCatalogoDinamicoCasoDeUso> ObtenerCatalogoDinamico { get; } = new(MockBehavior.Strict);

    /// <summary>Obtiene el mock de empresas.</summary>
    public Mock<IObtenerEmpresasCasoDeUso> ObtenerEmpresas { get; } = new(MockBehavior.Loose);

    /// <summary>Obtiene el mock de grupos de producto.</summary>
    public Mock<IObtenerGruposProductoCasoDeUso> ObtenerGruposProducto { get; } = new(MockBehavior.Loose);

    /// <summary>Obtiene el mock de productos.</summary>
    public Mock<IObtenerProductosCasoDeUso> ObtenerProductos { get; } = new(MockBehavior.Loose);

    /// <summary>Obtiene el mock de planes.</summary>
    public Mock<IObtenerPlanesCasoDeUso> ObtenerPlanes { get; } = new(MockBehavior.Loose);

    /// <summary>Obtiene el mock de planes con precios.</summary>
    public Mock<IObtenerPlanesConPreciosCasoDeUso> ObtenerPlanesConPrecios { get; } = new(MockBehavior.Loose);

    /// <summary>Obtiene el mock de registro de persona.</summary>
    public Mock<IRegistrarPersonaCasoDeUso> RegistrarPersona { get; } = new(MockBehavior.Loose);

    /// <summary>Obtiene el mock de registro de propiedad.</summary>
    public Mock<IRegistrarPropiedadCasoDeUso> RegistrarPropiedad { get; } = new(MockBehavior.Loose);

    /// <summary>Obtiene el mock del determinador de error HTTP.</summary>
    public Mock<IDeterminadorErrorServicio> DeterminadorError { get; } = new(MockBehavior.Loose);

    /// <summary>Obtiene el mock del proveedor de id de traza.</summary>
    public Mock<IProveedorIdTrace> ProveedorIdTrace { get; } = new(MockBehavior.Loose);

    /// <summary>Obtiene el mock del proveedor de parámetros de query.</summary>
    public Mock<IProveedorParametrosQuery> ProveedorParametrosQuery { get; } = new(MockBehavior.Strict);

    /// <summary>
    /// Crea el controlador con las dependencias agrupadas y el logger indicado.
    /// </summary>
    /// <param name="loggerPort">Puerto de logging (real o mock).</param>
    /// <returns>Instancia del controlador bajo prueba.</returns>
    public CatalogoControlador CrearControlador(ILoggerPort loggerPort)
    {
        var consultas = new CatalogoCasosDeUsoConsultas(
            ObtenerCatalogoDinamico.Object,
            ObtenerEmpresas.Object,
            ObtenerGruposProducto.Object,
            ObtenerProductos.Object,
            ObtenerPlanes.Object,
            ObtenerPlanesConPrecios.Object);
        var registros = new CatalogoCasosDeUsoRegistros(RegistrarPersona.Object, RegistrarPropiedad.Object);
        var casos = new CatalogoCasosDeUsoAgrupados(consultas, registros);
        var infra = new CatalogoServiciosInfraestructuraAgrupados(
            DeterminadorError.Object,
            ProveedorIdTrace.Object,
            ProveedorParametrosQuery.Object);
        return new CatalogoControlador(casos, infra, loggerPort);
    }
}
