using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ObtenerDatosAdicionalesPersonaContratanteDiferenteCasoDeUso.
/// Caso de uso complejo con múltiples dependencias agrupadas.
/// </summary>
public class ObtenerDatosAdicionalesPersonaContratanteDiferenteCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IDependenciasServiciosObtencionDatos> _mockServiciosObtencion;
    private readonly Mock<IDependenciasRepositoriosCertificado> _mockRepositorios;
    private readonly Mock<IDependenciasAdicionalesEnriquecerCertificado> _mockDependenciasAdicionales;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ObtenerDatosAdicionalesPersonaContratanteDiferenteCasoDeUsoPruebasUnitarias()
    {
        _mockServiciosObtencion = new Mock<IDependenciasServiciosObtencionDatos>();
        _mockRepositorios = new Mock<IDependenciasRepositoriosCertificado>();
        _mockDependenciasAdicionales = new Mock<IDependenciasAdicionalesEnriquecerCertificado>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    [Fact]
    public void Constructor_ConServiciosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerDatosAdicionalesPersonaContratanteDiferenteCasoDeUso(null!, _mockRepositorios.Object, _mockDependenciasAdicionales.Object, _mockLogger.Object));
        Assert.Equal("serviciosObtencionDatos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerDatosAdicionalesPersonaContratanteDiferenteCasoDeUso(_mockServiciosObtencion.Object, _mockRepositorios.Object, _mockDependenciasAdicionales.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }
}
