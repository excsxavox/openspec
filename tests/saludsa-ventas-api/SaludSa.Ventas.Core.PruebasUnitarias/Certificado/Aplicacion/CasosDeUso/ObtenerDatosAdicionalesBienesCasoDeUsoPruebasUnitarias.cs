using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ObtenerDatosAdicionalesBienesCasoDeUso.
/// Caso de uso complejo con múltiples dependencias agrupadas.
/// </summary>
public class ObtenerDatosAdicionalesBienesCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IDependenciasServiciosObtencionDatos> _mockServiciosObtencion;
    private readonly Mock<IDependenciasAdicionalesEnriquecerCertificado> _mockDependenciasAdicionales;
    private readonly Mock<IDependenciasRepositoriosCertificado> _mockRepositorios;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ObtenerDatosAdicionalesBienesCasoDeUsoPruebasUnitarias()
    {
        _mockServiciosObtencion = new Mock<IDependenciasServiciosObtencionDatos>();
        _mockDependenciasAdicionales = new Mock<IDependenciasAdicionalesEnriquecerCertificado>();
        _mockRepositorios = new Mock<IDependenciasRepositoriosCertificado>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    [Fact]
    public void Constructor_ConServiciosObtencionDatosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerDatosAdicionalesBienesCasoDeUso(null!, _mockDependenciasAdicionales.Object, _mockRepositorios.Object, _mockLogger.Object));
        Assert.Equal("serviciosObtencionDatos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerDatosAdicionalesBienesCasoDeUso(_mockServiciosObtencion.Object, _mockDependenciasAdicionales.Object, _mockRepositorios.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }
}
