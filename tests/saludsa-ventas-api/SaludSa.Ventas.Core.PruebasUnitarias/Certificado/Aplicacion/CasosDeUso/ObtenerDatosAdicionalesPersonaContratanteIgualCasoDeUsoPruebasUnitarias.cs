using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ObtenerDatosAdicionalesPersonaContratanteIgualCasoDeUso.
/// Caso de uso complejo con múltiples dependencias agrupadas.
/// </summary>
public class ObtenerDatosAdicionalesPersonaContratanteIgualCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IDependenciasRepositoriosCertificado> _mockRepositorios;
    private readonly Mock<IDependenciasAdicionalesEnriquecerCertificado> _mockDependenciasAdicionales;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ObtenerDatosAdicionalesPersonaContratanteIgualCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorios = new Mock<IDependenciasRepositoriosCertificado>();
        _mockDependenciasAdicionales = new Mock<IDependenciasAdicionalesEnriquecerCertificado>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    [Fact]
    public void Constructor_ConRepositoriosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerDatosAdicionalesPersonaContratanteIgualCasoDeUso(null!, _mockDependenciasAdicionales.Object, _mockLogger.Object));
        Assert.Equal("repositorios", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerDatosAdicionalesPersonaContratanteIgualCasoDeUso(_mockRepositorios.Object, _mockDependenciasAdicionales.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }
}
