using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ObtenerVentaCompletaPorIdCasoDeUso.
/// </summary>
public class ObtenerVentaCompletaPorIdCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IVentaRepositorio> _mockVentaRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ObtenerVentaCompletaPorIdCasoDeUsoPruebasUnitarias()
    {
        _mockVentaRepositorio = new Mock<IVentaRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    [Fact]
    public void Constructor_ConVentaRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerVentaCompletaPorIdCasoDeUso(
                null!,
                null!,
                null!,
                _mockLogger.Object));
        Assert.Equal("ventaRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConsultarDocumentosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerVentaCompletaPorIdCasoDeUso(
                _mockVentaRepositorio.Object,
                null!,
                null!,
                _mockLogger.Object));
        Assert.Equal("consultarDocumentosCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConRepositoriosClienteNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerVentaCompletaPorIdCasoDeUso(
                _mockVentaRepositorio.Object,
                null!,
                null!,
                _mockLogger.Object));
        Assert.Equal("consultarDocumentosCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerVentaCompletaPorIdCasoDeUso(
                _mockVentaRepositorio.Object,
                null!,
                null!,
                null!));
        Assert.Equal("consultarDocumentosCasoDeUso", ex.ParamName);
    }
}
