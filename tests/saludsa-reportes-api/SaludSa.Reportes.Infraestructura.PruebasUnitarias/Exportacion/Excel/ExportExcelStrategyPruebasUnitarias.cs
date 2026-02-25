using Moq;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.Puertos;
using Reportes.Dominio.Entidades;
using Reportes.Infraestructura.Exportacion.Excel;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Exportacion.Excel;

/// <summary>
/// Pruebas unitarias para <see cref="ExportExcelStrategy"/>.
/// </summary>
public class ExportExcelStrategyPruebasUnitarias
{
    [Fact]
    public void Constructor_SinParametros_DeberiaInstanciarseCorrectamente()
    {
        var estrategia = new ExportExcelStrategy();

        Assert.NotNull(estrategia);
    }

    [Fact]
    public void Tipo_DeberiaRetornarExcel()
    {
        var estrategia = new ExportExcelStrategy();

        Assert.Equal(ExportType.Excel, estrategia.Tipo);
    }

    [Fact]
    public void Exportar_ConReporteYBuilder_DeberiaRetornarResultadoDeBuild()
    {
        var estrategia = new ExportExcelStrategy();
        var reporteEsperado = new byte[] { 1, 2, 3 };
        var mockReporte = new Mock<IReporte>();
        var mockBuilder = new Mock<IReporteBuilder>();
        mockBuilder
            .Setup(b => b.Build())
            .Returns(reporteEsperado);

        var resultado = estrategia.Exportar(mockReporte.Object, mockBuilder.Object);

        Assert.Equal(reporteEsperado, resultado);
        mockBuilder.Verify(b => b.Build(), Times.Once);
    }
}
