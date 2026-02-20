using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Shared.Aplicacion.UnidadTrabajo;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para EnriquecerCertificadoRequestDesdeVentaCasoDeUso.
/// Caso de uso complejo con muchas dependencias (servicios, repositorios, factory).
/// </summary>
public class EnriquecerCertificadoRequestDesdeVentaCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IDependenciasRepositoriosCertificado> _mockRepositorios;
    private readonly Mock<IDependenciasServiciosObtencionDatos> _mockServiciosObtencion;
    private readonly Mock<IRegistroAffinityServicio> _mockRegistroAffinity;
    private readonly Mock<IConstruccionRequestServicio> _mockConstruccionRequest;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IDependenciasAdicionalesEnriquecerCertificado> _mockDependenciasAdicionales;
    private readonly Mock<IVentasUnidadTrabajo> _mockUnidadTrabajo;
    private readonly Mock<IObtenerDatosAdicionalesFactory> _mockFactory;

    public EnriquecerCertificadoRequestDesdeVentaCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorios = new Mock<IDependenciasRepositoriosCertificado>();
        _mockServiciosObtencion = new Mock<IDependenciasServiciosObtencionDatos>();
        _mockRegistroAffinity = new Mock<IRegistroAffinityServicio>();
        _mockConstruccionRequest = new Mock<IConstruccionRequestServicio>();
        _mockLogger = new Mock<ILoggerPort>();
        _mockDependenciasAdicionales = new Mock<IDependenciasAdicionalesEnriquecerCertificado>();
        _mockUnidadTrabajo = new Mock<IVentasUnidadTrabajo>();
        _mockFactory = new Mock<IObtenerDatosAdicionalesFactory>();
    }

    [Fact]
    public void Constructor_ConRepositoriosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaCasoDeUso(
                null!, _mockServiciosObtencion.Object, _mockRegistroAffinity.Object,
                _mockConstruccionRequest.Object, _mockLogger.Object,
                _mockDependenciasAdicionales.Object, _mockUnidadTrabajo.Object, _mockFactory.Object));
        Assert.Equal("repositorios", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaCasoDeUso(
                _mockRepositorios.Object, _mockServiciosObtencion.Object, _mockRegistroAffinity.Object,
                _mockConstruccionRequest.Object, null!,
                _mockDependenciasAdicionales.Object, _mockUnidadTrabajo.Object, _mockFactory.Object));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaCasoDeUso(
                _mockRepositorios.Object, _mockServiciosObtencion.Object, _mockRegistroAffinity.Object,
                _mockConstruccionRequest.Object, _mockLogger.Object,
                _mockDependenciasAdicionales.Object, _mockUnidadTrabajo.Object, null!));
        Assert.Equal("obtenerDatosAdicionalesFactory", ex.ParamName);
    }
}
