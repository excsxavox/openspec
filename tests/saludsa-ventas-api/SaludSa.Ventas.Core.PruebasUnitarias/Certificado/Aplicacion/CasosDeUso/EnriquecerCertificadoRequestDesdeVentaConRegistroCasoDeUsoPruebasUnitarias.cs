using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Shared.Aplicacion.UnidadTrabajo;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para EnriquecerCertificadoRequestDesdeVentaConRegistroCasoDeUso.
/// Caso de uso complejo con múltiples dependencias agrupadas y acceso a BD.
/// </summary>
public class EnriquecerCertificadoRequestDesdeVentaConRegistroCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IDependenciasRepositoriosCertificado> _mockRepositorios;
    private readonly Mock<IDependenciasServiciosObtencionDatos> _mockServiciosObtencion;
    private readonly Mock<IRegistroAffinityServicio> _mockRegistroAffinity;
    private readonly Mock<IConstruccionRequestServicio> _mockConstruccionRequest;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IDependenciasAdicionalesEnriquecerCertificado> _mockDependenciasAdicionales;
    private readonly Mock<IVentasUnidadTrabajo> _mockUnidadTrabajo;

    public EnriquecerCertificadoRequestDesdeVentaConRegistroCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorios = new Mock<IDependenciasRepositoriosCertificado>();
        _mockServiciosObtencion = new Mock<IDependenciasServiciosObtencionDatos>();
        _mockRegistroAffinity = new Mock<IRegistroAffinityServicio>();
        _mockConstruccionRequest = new Mock<IConstruccionRequestServicio>();
        _mockLogger = new Mock<ILoggerPort>();
        _mockDependenciasAdicionales = new Mock<IDependenciasAdicionalesEnriquecerCertificado>();
        _mockUnidadTrabajo = new Mock<IVentasUnidadTrabajo>();
    }

    [Fact]
    public void Constructor_ConRepositoriosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaConRegistroCasoDeUso(
                null!, _mockServiciosObtencion.Object, _mockRegistroAffinity.Object,
                _mockConstruccionRequest.Object, _mockLogger.Object,
                _mockDependenciasAdicionales.Object, _mockUnidadTrabajo.Object));
        Assert.Equal("repositorios", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServiciosObtencionDatosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaConRegistroCasoDeUso(
                _mockRepositorios.Object, null!, _mockRegistroAffinity.Object,
                _mockConstruccionRequest.Object, _mockLogger.Object,
                _mockDependenciasAdicionales.Object, _mockUnidadTrabajo.Object));
        Assert.Equal("serviciosObtencionDatos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConRegistroAffinityNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaConRegistroCasoDeUso(
                _mockRepositorios.Object, _mockServiciosObtencion.Object, null!,
                _mockConstruccionRequest.Object, _mockLogger.Object,
                _mockDependenciasAdicionales.Object, _mockUnidadTrabajo.Object));
        Assert.Equal("registroAffinityServicio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConstruccionRequestNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaConRegistroCasoDeUso(
                _mockRepositorios.Object, _mockServiciosObtencion.Object, _mockRegistroAffinity.Object,
                null!, _mockLogger.Object,
                _mockDependenciasAdicionales.Object, _mockUnidadTrabajo.Object));
        Assert.Equal("construccionRequestServicio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaConRegistroCasoDeUso(
                _mockRepositorios.Object, _mockServiciosObtencion.Object, _mockRegistroAffinity.Object,
                _mockConstruccionRequest.Object, null!,
                _mockDependenciasAdicionales.Object, _mockUnidadTrabajo.Object));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConDependenciasAdicionalesNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaConRegistroCasoDeUso(
                _mockRepositorios.Object, _mockServiciosObtencion.Object, _mockRegistroAffinity.Object,
                _mockConstruccionRequest.Object, _mockLogger.Object,
                null!, _mockUnidadTrabajo.Object));
        Assert.Equal("dependenciasAdicionales", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConUnidadTrabajoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaConRegistroCasoDeUso(
                _mockRepositorios.Object, _mockServiciosObtencion.Object, _mockRegistroAffinity.Object,
                _mockConstruccionRequest.Object, _mockLogger.Object,
                _mockDependenciasAdicionales.Object, null!));
        Assert.Equal("unidadTrabajo", ex.ParamName);
    }
}
