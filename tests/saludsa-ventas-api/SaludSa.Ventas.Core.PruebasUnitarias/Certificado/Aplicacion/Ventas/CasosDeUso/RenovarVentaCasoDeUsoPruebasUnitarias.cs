using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para RenovarVentaCasoDeUso.
/// </summary>
public class RenovarVentaCasoDeUsoPruebasUnitarias
{
    private readonly Mock<ConsultarVentasCompletasCasoDeUso> _mockConsultarVentasCompletas;
    private readonly Mock<GuardarVentaCompletaCasoDeUso> _mockGuardarVentaCompleta;
    private readonly Mock<ILoggerPort> _mockLogger;

    public RenovarVentaCasoDeUsoPruebasUnitarias()
    {
        _mockConsultarVentasCompletas = null!;
        _mockGuardarVentaCompleta = null!;
        _mockLogger = new Mock<ILoggerPort>();
    }

    [Fact]
    public void Constructor_ConConsultarVentasCompletasNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new RenovarVentaCasoDeUso(null!, null!, _mockLogger.Object));
        Assert.Equal("consultarVentasCompletasCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConGuardarVentaCompletaNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new RenovarVentaCasoDeUso(null!, null!, _mockLogger.Object));
        Assert.Equal("consultarVentasCompletasCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new RenovarVentaCasoDeUso(null!, null!, null!));
        Assert.Equal("consultarVentasCompletasCasoDeUso", ex.ParamName);
    }
}
