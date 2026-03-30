using ClosedXML.Excel;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Exportacion.Excel;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Exportacion.Excel;

/// <summary>
/// Pruebas unitarias para <see cref="FacturacionDetalleLiquidacionExcelBuilder"/> (vía InternalsVisibleTo).
/// </summary>
public class FacturacionDetalleLiquidacionExcelBuilderPruebasUnitarias
{
    [Fact]
    public void NumeroColumnasAnchoCabecera_DeberiaSerSiete()
    {
        Assert.Equal(7, FacturacionDetalleLiquidacionExcelBuilder.NumeroColumnasAnchoCabecera);
    }

    [Fact]
    public void EscribirCuerpoEnHoja_ConListasVacias_NoDeberiaLanzar()
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Reporte");
        var cuerpo = new FacturacionDetalleLiquidacionCuerpoHoja(
            new FacturacionDetalleLiquidacionTablasParaExcel(
                [],
                [],
                [],
                [],
                [],
                []),
            null,
            "31/12/2024");

        FacturacionDetalleLiquidacionExcelBuilder.EscribirCuerpoEnHoja(ws, 1, cuerpo);

        Assert.False(ws.ShowGridLines);
    }

    /// <summary>
    /// El export de detalle liquidación usa columna de inicio 3 (C); el cuerpo debe alinearse a esa columna.
    /// </summary>
    [Fact]
    public void EscribirCuerpoEnHoja_ConColumnaInicioTres_EncabezadoResumenDeberiaEstarEnColumnaC()
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Reporte");
        var cuerpo = new FacturacionDetalleLiquidacionCuerpoHoja(
            new FacturacionDetalleLiquidacionTablasParaExcel(
                [],
                [],
                [],
                [],
                [],
                []),
            null,
            "31/12/2024");

        FacturacionDetalleLiquidacionExcelBuilder.EscribirCuerpoEnHoja(ws, 1, cuerpo, 3);

        static string TextoVisibleFila1(IXLWorksheet hoja, int columna)
        {
            var celda = hoja.Cell(1, columna);
            if (celda.IsMerged())
            {
                var rango = celda.MergedRange();
                return rango.FirstCell().GetString();
            }

            return celda.GetString();
        }

        Assert.DoesNotContain("Resumen", TextoVisibleFila1(ws, 2), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Resumen", TextoVisibleFila1(ws, 3), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void EscribirCuerpoEnHoja_ConDatosMinimos_DeberiaGenerarCeldas()
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Reporte");
        var totales = new List<LiquidacionTotalesCabeceraItemDto>
        {
            new()
            {
                TotalDevoluciones = 10,
                VentaTotal = 100
            }
        };
        var subDet = new List<LiquidacionCabeceraSubDetalleDiarioItemDto> { new() { PlanesVendido = 3 } };
        var comp = new List<TarifaPlanProductoComponentesPrimasItemDto>
        {
            new()
            {
                PrimaTotal = 1000,
                PrimaNeta = 800,
                CmpEsPrincipal = 1,
                Total = 50,
                NombreEmpresaComponente = "Superintendencia de Bancos",
                CmpComponenteTarifa = "X",
                TotalDebe = 1,
                TotalHaber = 2,
                CmpPorcentaje = 3.84m
            }
        };

        var cuerpo = new FacturacionDetalleLiquidacionCuerpoHoja(
            new FacturacionDetalleLiquidacionTablasParaExcel(
                totales,
                [new LiquidacionPagosMensualesPrimerPagoDesgloseItemDto { Cantidad = 1 }],
                [new LiquidacionPagosMensualesSegundoPagoDesgloseItemDto { Cantidad = 2 }],
                [new LiquidacionCobrosNoRealizadosDesgloceItemDto { Cantidad = 1 }],
                subDet,
                comp),
            "01/12/2024",
            "31/12/2024");

        FacturacionDetalleLiquidacionExcelBuilder.EscribirCuerpoEnHoja(ws, 1, cuerpo);

        var textoHoja = string.Join("|", ws.CellsUsed().Select(c => c.GetString()));
        Assert.Contains("Resumen de valores", textoHoja, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Distribución de primas", textoHoja, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void EscribirCuerpoEnHoja_Resumen_DevolucionesSiempreNegativasEnCelda()
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("R");
        const int colValor = 3;
        var totales = new List<LiquidacionTotalesCabeceraItemDto>
        {
            new() { TotalDevoluciones = 10, VentaTotal = 100 }
        };
        var cuerpo = new FacturacionDetalleLiquidacionCuerpoHoja(
            new FacturacionDetalleLiquidacionTablasParaExcel(totales, [], [], [], [], []),
            null,
            "31/12/2024");

        FacturacionDetalleLiquidacionExcelBuilder.EscribirCuerpoEnHoja(ws, 1, cuerpo);

        Assert.Equal(-10d, ws.Cell(3, colValor).GetDouble(), 5);
    }

    [Fact]
    public void EscribirCuerpoEnHoja_Resumen_NetoRepartir_EsVentaTotalMenosSuperintendencia()
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("R");
        const int colValor = 3;
        const int filaNeto = 9;
        var totales = new List<LiquidacionTotalesCabeceraItemDto>
        {
            new() { VentaTotal = 109_983.41m }
        };
        var comp = new List<TarifaPlanProductoComponentesPrimasItemDto>
        {
            new()
            {
                PrimaTotal = 1000,
                PrimaNeta = 106_056.68m,
                CmpEsPrincipal = 1,
                Total = 9_916.73m,
                NombreEmpresaComponente = "Superintendencia de Bancos"
            }
        };
        var cuerpo = new FacturacionDetalleLiquidacionCuerpoHoja(
            new FacturacionDetalleLiquidacionTablasParaExcel(totales, [], [], [], [], comp),
            null,
            "31/10/2025");

        FacturacionDetalleLiquidacionExcelBuilder.EscribirCuerpoEnHoja(ws, 1, cuerpo);

        Assert.Equal(100_066.68d, ws.Cell(filaNeto, colValor).GetDouble(), 2);
        Assert.Contains("Superintendencia de Bancos", ws.Cell(7, colValor - 1).GetString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void EscribirCuerpoEnHoja_Resumen_VariasEmpresasPrincipales_UnaFilaPorNombreYNetoCorrecto()
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("R");
        const int colEtiqueta = 2;
        const int colValor = 3;
        const int filaNeto = 10;
        var totales = new List<LiquidacionTotalesCabeceraItemDto>
        {
            new() { VentaTotal = 1_000m }
        };
        var comp = new List<TarifaPlanProductoComponentesPrimasItemDto>
        {
            new()
            {
                CmpEsPrincipal = 1,
                NombreEmpresaComponente = "IESS",
                Total = 100m,
                CmpComponenteTarifa = "A"
            },
            new()
            {
                CmpEsPrincipal = 1,
                NombreEmpresaComponente = "Superintendencia de Bancos",
                Total = 200m,
                CmpComponenteTarifa = "B"
            }
        };
        var cuerpo = new FacturacionDetalleLiquidacionCuerpoHoja(
            new FacturacionDetalleLiquidacionTablasParaExcel(totales, [], [], [], [], comp),
            null,
            "31/10/2025");

        FacturacionDetalleLiquidacionExcelBuilder.EscribirCuerpoEnHoja(ws, 1, cuerpo);

        Assert.Equal("IESS", ws.Cell(7, colEtiqueta).GetString());
        Assert.Equal(100d, ws.Cell(7, colValor).GetDouble(), 2);
        Assert.Equal("Superintendencia de Bancos", ws.Cell(8, colEtiqueta).GetString());
        Assert.Equal(200d, ws.Cell(8, colValor).GetDouble(), 2);
        Assert.Equal(700d, ws.Cell(filaNeto, colValor).GetDouble(), 2);
    }

    [Fact]
    public void EscribirCuerpoEnHoja_ConGrupoNoSuper_DeberiaRenderizarSinRamaSuper()
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("R");
        var comp = new List<TarifaPlanProductoComponentesPrimasItemDto>
        {
            new()
            {
                PrimaTotal = 100,
                PrimaNeta = 90,
                NombreEmpresaComponente = "Otra empresa",
                CmpComponenteTarifa = "Comp",
                TotalDebe = 10,
                TotalHaber = 5,
                Total = 15,
                CmpPorcentaje = 10m
            }
        };
        var cuerpo = new FacturacionDetalleLiquidacionCuerpoHoja(
            new FacturacionDetalleLiquidacionTablasParaExcel([], [], [], [], [], comp),
            null,
            "31/12/2024");

        FacturacionDetalleLiquidacionExcelBuilder.EscribirCuerpoEnHoja(ws, 1, cuerpo);

        Assert.True(ws.CellsUsed().Any());
    }

    [Fact]
    public void EscribirCuerpoEnHoja_MismoRubroRepetidoBajoEmpresa_DeberiaConsolidarUnaSolaFilaDetalle()
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("R");
        var comp = new List<TarifaPlanProductoComponentesPrimasItemDto>
        {
            new()
            {
                PrimaTotal = 300,
                PrimaNeta = 200,
                NombreEmpresaComponente = "Banco Internacional",
                CmpComponenteTarifa = "incentivos",
                TotalDebe = 5,
                TotalHaber = 0,
                Total = 5,
                CmpPorcentaje = 2.5m
            },
            new()
            {
                PrimaTotal = 300,
                PrimaNeta = 200,
                NombreEmpresaComponente = "Banco Internacional",
                CmpComponenteTarifa = "Incentivos",
                TotalDebe = 10,
                TotalHaber = 0,
                Total = 10,
                CmpPorcentaje = 5m
            },
            new()
            {
                PrimaTotal = 300,
                PrimaNeta = 200,
                NombreEmpresaComponente = "Banco Internacional",
                CmpComponenteTarifa = "Comisión Banco Internacional",
                TotalDebe = 1,
                TotalHaber = 0,
                Total = 1,
                CmpPorcentaje = 0.5m
            }
        };

        var cuerpo = new FacturacionDetalleLiquidacionCuerpoHoja(
            new FacturacionDetalleLiquidacionTablasParaExcel([], [], [], [], [], comp),
            null,
            "31/10/2025");

        FacturacionDetalleLiquidacionExcelBuilder.EscribirCuerpoEnHoja(ws, 1, cuerpo);

        var celdasConIncentivos = ws.CellsUsed()
            .Select(c => c.GetString())
            .Count(t => t.Contains("incentivos", StringComparison.OrdinalIgnoreCase));

        Assert.Equal(1, celdasConIncentivos);

        const int columnaTotalDistribucion = 7;
        var filasConTotal15EnColumnaTotal = ws.CellsUsed()
            .Where(c => c.Address.ColumnNumber == columnaTotalDistribucion && c.DataType == XLDataType.Number)
            .Count(c => Math.Abs(c.GetDouble() - 15d) < 0.0001);
        Assert.Equal(1, filasConTotal15EnColumnaTotal);
    }
}
