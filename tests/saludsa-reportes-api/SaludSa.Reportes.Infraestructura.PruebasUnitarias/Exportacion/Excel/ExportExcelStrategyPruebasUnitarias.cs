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
    public void Tipo_DeberiaSerExcel()
    {
        var estrategia = new ExportExcelStrategy();
        Assert.Equal(ExportType.Excel, estrategia.Tipo);
    }

    [Fact]
    public void Exportar_ConBuilderQueRetornaBytes_DeberiaRetornarMismosBytes()
    {
        var estrategia = new ExportExcelStrategy();
        var reporte = new Mock<IReporte>().Object;
        var bytesEsperados = new byte[] { 0x50, 0x4B, 0x03, 0x04 }; // cabecera ZIP/Excel
        var mockBuilder = new Mock<IReporteBuilder>();
        mockBuilder.Setup(b => b.Build()).Returns(bytesEsperados);

        var resultado = estrategia.Exportar(reporte, mockBuilder.Object);

        Assert.NotNull(resultado);
        Assert.Equal(bytesEsperados, resultado);
        mockBuilder.Verify(b => b.Build(), Times.Once);
    }

    [Fact]
    public void Exportar_ConBuilderQueRetornaArrayVacio_DeberiaRetornarArrayVacio()
    {
        var estrategia = new ExportExcelStrategy();
        var reporte = new Mock<IReporte>().Object;
        var mockBuilder = new Mock<IReporteBuilder>();
        mockBuilder.Setup(b => b.Build()).Returns(Array.Empty<byte>());

        var resultado = estrategia.Exportar(reporte, mockBuilder.Object);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }
}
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
