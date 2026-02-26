using Moq;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios.Dependencias;

/// <summary>
/// Pruebas unitarias para <see cref="DependenciasServiciosCustomerSupportFichaCliente"/>.
/// </summary>
public class DependenciasServiciosCustomerSupportFichaClientePruebasUnitarias
{
    [Fact]
    public void Constructor_ConIncidentesNull_DeberiaLanzarArgumentNullException()
    {
        var mockControlCalidad = new Mock<IServicioControlCalidadCustomerSupport>();
        var mockCitas = new Mock<IServicioCitasCustomerSupport>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasServiciosCustomerSupportFichaCliente(
                null!,
                mockControlCalidad.Object,
                mockCitas.Object));

        Assert.Equal("incidentes", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConControlCalidadNull_DeberiaLanzarArgumentNullException()
    {
        var mockIncidentes = new Mock<IServicioIncidentesCustomerSupport>();
        var mockCitas = new Mock<IServicioCitasCustomerSupport>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasServiciosCustomerSupportFichaCliente(
                mockIncidentes.Object,
                null!,
                mockCitas.Object));

        Assert.Equal("controlCalidad", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConCitasNull_DeberiaLanzarArgumentNullException()
    {
        var mockIncidentes = new Mock<IServicioIncidentesCustomerSupport>();
        var mockControlCalidad = new Mock<IServicioControlCalidadCustomerSupport>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasServiciosCustomerSupportFichaCliente(
                mockIncidentes.Object,
                mockControlCalidad.Object,
                null!));

        Assert.Equal("citas", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConTodosLosServicios_DeberiaExponerPropiedadesCorrectamente()
    {
        var mockIncidentes = new Mock<IServicioIncidentesCustomerSupport>();
        var mockControlCalidad = new Mock<IServicioControlCalidadCustomerSupport>();
        var mockCitas = new Mock<IServicioCitasCustomerSupport>();

        var dependencias = new DependenciasServiciosCustomerSupportFichaCliente(
            mockIncidentes.Object,
            mockControlCalidad.Object,
            mockCitas.Object);

        Assert.Same(mockIncidentes.Object, dependencias.Incidentes);
        Assert.Same(mockControlCalidad.Object, dependencias.ControlCalidad);
        Assert.Same(mockCitas.Object, dependencias.Citas);
    }
}
