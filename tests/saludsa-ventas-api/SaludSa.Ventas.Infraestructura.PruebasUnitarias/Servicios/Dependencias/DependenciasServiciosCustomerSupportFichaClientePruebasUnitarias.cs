using Moq;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios.Dependencias;

/// <summary>
/// Pruebas unitarias para <see cref="DependenciasServiciosCustomerSupportFichaCliente"/>.
/// </summary>
public class DependenciasServiciosCustomerSupportFichaClientePruebasUnitarias
{
    private static (Mock<IServicioIncidentesCustomerSupport>, Mock<IServicioControlCalidadCustomerSupport>, Mock<IServicioCitasCustomerSupport>, Mock<IServicioCustomerServiceCustomerSupport>, Mock<IServicioWelcomeCampaignCustomerSupport>) CrearMocks()
    {
        return (
            new Mock<IServicioIncidentesCustomerSupport>(),
            new Mock<IServicioControlCalidadCustomerSupport>(),
            new Mock<IServicioCitasCustomerSupport>(),
            new Mock<IServicioCustomerServiceCustomerSupport>(),
            new Mock<IServicioWelcomeCampaignCustomerSupport>());
    }

    [Fact]
    public void Constructor_ConIncidentesNull_DeberiaLanzarArgumentNullException()
    {
        var (_, mockControlCalidad, mockCitas, mockCustomerService, mockWelcomeCampaign) = CrearMocks();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasServiciosCustomerSupportFichaCliente(
                null!,
                mockControlCalidad.Object,
                mockCitas.Object,
                mockCustomerService.Object,
                mockWelcomeCampaign.Object));

        Assert.Equal("incidentes", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConControlCalidadNull_DeberiaLanzarArgumentNullException()
    {
        var (mockIncidentes, _, mockCitas, mockCustomerService, mockWelcomeCampaign) = CrearMocks();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasServiciosCustomerSupportFichaCliente(
                mockIncidentes.Object,
                null!,
                mockCitas.Object,
                mockCustomerService.Object,
                mockWelcomeCampaign.Object));

        Assert.Equal("controlCalidad", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConCitasNull_DeberiaLanzarArgumentNullException()
    {
        var (mockIncidentes, mockControlCalidad, _, mockCustomerService, mockWelcomeCampaign) = CrearMocks();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasServiciosCustomerSupportFichaCliente(
                mockIncidentes.Object,
                mockControlCalidad.Object,
                null!,
                mockCustomerService.Object,
                mockWelcomeCampaign.Object));

        Assert.Equal("citas", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConCustomerServiceNull_DeberiaLanzarArgumentNullException()
    {
        var (mockIncidentes, mockControlCalidad, mockCitas, _, mockWelcomeCampaign) = CrearMocks();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasServiciosCustomerSupportFichaCliente(
                mockIncidentes.Object,
                mockControlCalidad.Object,
                mockCitas.Object,
                null!,
                mockWelcomeCampaign.Object));

        Assert.Equal("customerService", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConWelcomeCampaignNull_DeberiaLanzarArgumentNullException()
    {
        var (mockIncidentes, mockControlCalidad, mockCitas, mockCustomerService, _) = CrearMocks();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasServiciosCustomerSupportFichaCliente(
                mockIncidentes.Object,
                mockControlCalidad.Object,
                mockCitas.Object,
                mockCustomerService.Object,
                null!));

        Assert.Equal("welcomeCampaign", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConTodosLosServicios_DeberiaExponerPropiedadesCorrectamente()
    {
        var (mockIncidentes, mockControlCalidad, mockCitas, mockCustomerService, mockWelcomeCampaign) = CrearMocks();

        var dependencias = new DependenciasServiciosCustomerSupportFichaCliente(
            mockIncidentes.Object,
            mockControlCalidad.Object,
            mockCitas.Object,
            mockCustomerService.Object,
            mockWelcomeCampaign.Object);

        Assert.Same(mockIncidentes.Object, dependencias.Incidentes);
        Assert.Same(mockControlCalidad.Object, dependencias.ControlCalidad);
        Assert.Same(mockCitas.Object, dependencias.Citas);
        Assert.Same(mockCustomerService.Object, dependencias.CustomerService);
        Assert.Same(mockWelcomeCampaign.Object, dependencias.WelcomeCampaign);
    }
}
