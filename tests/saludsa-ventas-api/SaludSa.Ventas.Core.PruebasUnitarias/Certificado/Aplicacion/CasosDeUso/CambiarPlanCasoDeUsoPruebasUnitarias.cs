using Moq;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para CambiarPlanCasoDeUso.
/// </summary>
public class CambiarPlanCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServicioVenta> _mockServicioVenta;
    private readonly Mock<CrearVentaConClienteCasoDeUso> _mockCrearVentaCasoDeUso;
    private readonly Mock<ILoggerPort> _mockLogger;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias
    /// </summary>
    public CambiarPlanCasoDeUsoPruebasUnitarias()
    {
        _mockServicioVenta = new Mock<IServicioVenta>();
        _mockCrearVentaCasoDeUso = new Mock<CrearVentaConClienteCasoDeUso>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    [Fact]
    public void Constructor_ConServicioVentaNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CambiarPlanCasoDeUso(null!, _mockCrearVentaCasoDeUso.Object, _mockLogger.Object));
        Assert.Equal("servicioVenta", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConCrearVentaCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CambiarPlanCasoDeUso(_mockServicioVenta.Object, null!, _mockLogger.Object));
        Assert.Equal("crearVentaConClienteCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CambiarPlanCasoDeUso(_mockServicioVenta.Object, _mockCrearVentaCasoDeUso.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }
}
