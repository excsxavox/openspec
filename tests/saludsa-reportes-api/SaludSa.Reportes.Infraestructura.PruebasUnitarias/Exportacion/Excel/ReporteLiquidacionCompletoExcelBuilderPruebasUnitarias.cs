using ClosedXML.Excel;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Exportacion.Excel;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Exportacion.Excel;

/// <summary>
/// Pruebas unitarias para <see cref="ReporteLiquidacionCompletoExcelBuilder"/>.
/// </summary>
public class ReporteLiquidacionCompletoExcelBuilderPruebasUnitarias
{
    [Fact]
    public void Build_ConListasVacias_DeberiaDevolverExcelValido()
    {
        var resultado = ReporteLiquidacionCompletoExcelBuilder.Build(
            new List<ReporteLiquidacionResumenItemDto>(),
            new List<ReporteLiquidacionMensualProductoItemDto>(),
            new List<ReporteLiquidacionDistribucionPrimasItemDto>());

        Assert.NotNull(resultado);
        Assert.True(resultado.Length > 0);
        Assert.True(resultado[0] == 0x50 && resultado[1] == 0x4B);
    }

    [Fact]
    public void Build_ConListasVacias_DeberiaContenerTresHojas()
    {
        var resultado = ReporteLiquidacionCompletoExcelBuilder.Build(
            new List<ReporteLiquidacionResumenItemDto>(),
            new List<ReporteLiquidacionMensualProductoItemDto>(),
            new List<ReporteLiquidacionDistribucionPrimasItemDto>());

        using var stream = new MemoryStream(resultado);
        using var workbook = new XLWorkbook(stream);

        Assert.Equal(3, workbook.Worksheets.Count);
        Assert.Contains(workbook.Worksheets, w => w.Name == "Liquidación Resumen");
        Assert.Contains(workbook.Worksheets, w => w.Name == "Liquidación Mensual Producto");
        Assert.Contains(workbook.Worksheets, w => w.Name == "Liquidación Distribución Primas");
    }

    [Fact]
    public void Build_ConDatosResumen_DeberiaIncluirTituloYEncabezadosEnHojaResumen()
    {
        var datosResumen = new List<ReporteLiquidacionResumenItemDto>
        {
            new()
            {
                FechaAnioMes = "2024-01",
                Sponsor = "Sponsor A",
                Producto = "Producto X",
                PlanesVendido = 10,
                CobrosRealizados = 8
            }
        };

        var resultado = ReporteLiquidacionCompletoExcelBuilder.Build(
            datosResumen,
            new List<ReporteLiquidacionMensualProductoItemDto>(),
            new List<ReporteLiquidacionDistribucionPrimasItemDto>());

        using var stream = new MemoryStream(resultado);
        using var workbook = new XLWorkbook(stream);
        var hojaResumen = workbook.Worksheet("Liquidación Resumen");

        Assert.Equal("Reporte de Liquidación Resumen", hojaResumen.Cell(1, 1).GetString());
        Assert.Equal("FECHA_ANIO_MES", hojaResumen.Cell(2, 1).GetString());
        Assert.Equal("2024-01", hojaResumen.Cell(3, 1).GetString());
        Assert.Equal("Sponsor A", hojaResumen.Cell(3, 2).GetString());
    }

    [Fact]
    public void Build_ConDatosMensualProducto_DeberiaIncluirDatosEnHojaMensualProducto()
    {
        var datosMensual = new List<ReporteLiquidacionMensualProductoItemDto>
        {
            new()
            {
                FechaAnioMes = "2024-02",
                Sponsor = "Sponsor B",
                Producto = "Producto Y",
                MontoTotal = 1500.50m,
                NumeroPagos = 25
            }
        };

        var resultado = ReporteLiquidacionCompletoExcelBuilder.Build(
            new List<ReporteLiquidacionResumenItemDto>(),
            datosMensual,
            new List<ReporteLiquidacionDistribucionPrimasItemDto>());

        using var stream = new MemoryStream(resultado);
        using var workbook = new XLWorkbook(stream);
        var hojaMensual = workbook.Worksheet("Liquidación Mensual Producto");

        Assert.Equal("Reporte de Liquidación Mensual por Producto", hojaMensual.Cell(1, 1).GetString());
        Assert.Equal("FECHA_ANIO_MES", hojaMensual.Cell(2, 1).GetString());
        Assert.Equal("2024-02", hojaMensual.Cell(3, 1).GetString());
        Assert.Equal(1500.50m, hojaMensual.Cell(3, 4).GetValue<decimal>());
    }

    [Fact]
    public void Build_ConDatosDistribucionPrimas_DeberiaIncluirDatosEnHojaDistribucionPrimas()
    {
        var datosDistribucion = new List<ReporteLiquidacionDistribucionPrimasItemDto>
        {
            new()
            {
                FechaAnioMes = "2024-03",
                IdPlanProducto = 100,
                Sponsor = "Sponsor C",
                MontoTotal = 3200.75m
            }
        };

        var resultado = ReporteLiquidacionCompletoExcelBuilder.Build(
            new List<ReporteLiquidacionResumenItemDto>(),
            new List<ReporteLiquidacionMensualProductoItemDto>(),
            datosDistribucion);

        using var stream = new MemoryStream(resultado);
        using var workbook = new XLWorkbook(stream);
        var hojaDistribucion = workbook.Worksheet("Liquidación Distribución Primas");

        Assert.Equal("Reporte de Liquidación Distribución de Primas", hojaDistribucion.Cell(1, 1).GetString());
        Assert.Equal("2024-03", hojaDistribucion.Cell(3, 1).GetString());
        Assert.Equal(100, hojaDistribucion.Cell(3, 2).GetValue<int>());
        Assert.Equal(3200.75m, hojaDistribucion.Cell(3, 4).GetValue<decimal>());
    }

    [Fact]
    public void Build_ConTituloGeneralPersonalizado_NoDeberiaLanzarExcepcion()
    {
        var resultado = ReporteLiquidacionCompletoExcelBuilder.Build(
            new List<ReporteLiquidacionResumenItemDto>(),
            new List<ReporteLiquidacionMensualProductoItemDto>(),
            new List<ReporteLiquidacionDistribucionPrimasItemDto>(),
            "Mi reporte personalizado");

        Assert.NotNull(resultado);
        Assert.True(resultado.Length > 0);
    }

    [Fact]
    public void Build_ConDatosCompletosEnLasTresHojas_DeberiaGenerarExcelConsistente()
    {
        var datosResumen = new List<ReporteLiquidacionResumenItemDto>
        {
            new() { FechaAnioMes = "2024-01", Sponsor = "S1", Producto = "P1", TotalVentas = 1000m }
        };
        var datosMensual = new List<ReporteLiquidacionMensualProductoItemDto>
        {
            new() { FechaAnioMes = "2024-01", Sponsor = "S1", Producto = "P1", MontoTotal = 500m }
        };
        var datosDistribucion = new List<ReporteLiquidacionDistribucionPrimasItemDto>
        {
            new() { FechaAnioMes = "2024-01", IdPlanProducto = 1, Sponsor = "S1", MontoTotal = 250m }
        };

        var resultado = ReporteLiquidacionCompletoExcelBuilder.Build(datosResumen, datosMensual, datosDistribucion);

        using var stream = new MemoryStream(resultado);
        using var workbook = new XLWorkbook(stream);

        Assert.Equal(3, workbook.Worksheets.Count);
        var hojaResumen = workbook.Worksheet("Liquidación Resumen");
        var hojaMensual = workbook.Worksheet("Liquidación Mensual Producto");
        var hojaDistribucion = workbook.Worksheet("Liquidación Distribución Primas");
        Assert.NotNull(hojaResumen.LastRowUsed());
        Assert.NotNull(hojaMensual.LastRowUsed());
        Assert.NotNull(hojaDistribucion.LastRowUsed());
        Assert.Equal(3, hojaResumen.LastRowUsed()!.RowNumber());
        Assert.Equal(3, hojaMensual.LastRowUsed()!.RowNumber());
        Assert.Equal(3, hojaDistribucion.LastRowUsed()!.RowNumber());
    }

    [Fact]
    public void Build_ConValoresDecimalesNulos_DeberiaManejarCeldasVacias()
    {
        var datosResumen = new List<ReporteLiquidacionResumenItemDto>
        {
            new()
            {
                FechaAnioMes = "2024-01",
                Sponsor = "S",
                Producto = "P",
                PlanesVendido = null,
                CobrosRealizados = null
            }
        };

        var resultado = ReporteLiquidacionCompletoExcelBuilder.Build(
            datosResumen,
            new List<ReporteLiquidacionMensualProductoItemDto>(),
            new List<ReporteLiquidacionDistribucionPrimasItemDto>());

        using var stream = new MemoryStream(resultado);
        using var workbook = new XLWorkbook(stream);
        var hoja = workbook.Worksheet("Liquidación Resumen");

        Assert.Equal("2024-01", hoja.Cell(3, 1).GetString());
        Assert.True(hoja.Cell(3, 4).IsEmpty() || string.IsNullOrEmpty(hoja.Cell(3, 4).GetString()));
    }

}
