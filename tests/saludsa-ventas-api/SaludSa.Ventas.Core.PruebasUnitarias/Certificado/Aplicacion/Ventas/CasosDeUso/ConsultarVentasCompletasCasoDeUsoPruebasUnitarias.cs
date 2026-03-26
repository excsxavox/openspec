using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ConsultarVentasCompletasCasoDeUso.
/// </summary>
public class ConsultarVentasCompletasCasoDeUsoPruebasUnitarias
{
    private readonly Mock<ConsultarVentasCasoDeUso> _mockConsultarVentas;
    private readonly Mock<ConsultarDocumentosCasoDeUso> _mockConsultarDocumentos;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ConsultarVentasCompletasCasoDeUsoPruebasUnitarias()
    {
        _mockConsultarVentas = null!;
        _mockConsultarDocumentos = null!;
        _mockLogger = new Mock<ILoggerPort>();
    }

    [Fact]
    public void Constructor_ConConsultarVentasNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarVentasCompletasCasoDeUso(
                null!,
                null!,
                null!,
                _mockLogger.Object));
        Assert.Equal("consultarVentasCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarVentasCompletasCasoDeUso(
                null!,
                null!,
                null!,
                null!));
        Assert.Equal("consultarVentasCasoDeUso", ex.ParamName);
    }
}
