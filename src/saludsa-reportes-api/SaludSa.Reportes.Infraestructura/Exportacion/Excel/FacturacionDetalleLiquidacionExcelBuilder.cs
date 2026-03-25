using System.Globalization;
using ClosedXML.Excel;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;
using SaludSa.Compartido.Utilities;

namespace Reportes.Infraestructura.Exportacion.Excel;

/// <summary>
/// Construye un único Excel de detalle de liquidación (facturación): cabeceras (resumen + desglose) y tabla jerárquica de distribución, mismo esquema que el resto de reportes.
/// </summary>
internal static class FacturacionDetalleLiquidacionExcelBuilder
{
    private const string FormatoDecimal = "#,##0.00";
    private const string FormatoFecha = "dd/MM/yyyy";
    private const string Guion = "—";

    private static readonly XLColor ColorAzulOscuro = XLColor.FromHtml("#00338D");
    private static readonly XLColor ColorAzulCabeceraTarjeta = XLColor.FromHtml("#0073cf");
    private static readonly XLColor ColorAzulTextoValor = XLColor.FromHtml("#0070C0");
    private static readonly XLColor ColorRojo = XLColor.FromHtml("#C00000");
    private static readonly XLColor ColorVerdeNeto = XLColor.FromHtml("#00B050");
    private static readonly XLColor ColorVerdeFondoNeto = XLColor.FromHtml("#E2EFDA");
    private static readonly XLColor ColorBlanco = XLColor.White;
    private static readonly XLColor ColorGrisFondoGrupo = XLColor.FromHtml("#F2F2F2");

    /// <summary>Ancho en columnas alineado con la cabecera estándar (<see cref="ExcelReporteBuilder"/>): B..H (7 columnas).</summary>
    public const int NumeroColumnasAnchoCabecera = 7;

    private const int ColumnaInicio = 2;
    private const int ColumnaBloqueDesglose = 6;
    private const int UltimaColumnaTabla = 8;

    /// <summary>Prefijo de indentación visual para rubros bajo la fila de empresa en la tabla de distribución.</summary>
    private const string IndentacionRubroDistribucion = "    ";

    /// <summary>Ancho mínimo (unidades Excel) para columnas DEBE, HABER, subtotales, TOTAL y % PRIMA NETA.</summary>
    private const double AnchoMinimoColumnasImportes = 18;

    /// <summary>
    /// Escribe en la hoja el cuerpo del reporte (resumen, desglose y tabla de distribución). La cabecera con logos debe existir ya.
    /// </summary>
    public static void EscribirCuerpoEnHoja(IXLWorksheet ws, int filaInicio, FacturacionDetalleLiquidacionCuerpoHoja cuerpo)
    {
        ws.ShowGridLines = false;

        var fila = filaInicio;

        var t = cuerpo.Tablas;
        var sumDevoluciones = t.TotalesCabecera.Sum(x => x.TotalDevoluciones ?? 0);
        var sumVentaTotal = t.TotalesCabecera.Sum(x => x.VentaTotal ?? 0);
        var ventaSinDevoluciones = sumVentaTotal + sumDevoluciones;

        var primaTotalReferencia = t.ComponentesPrimas.FirstOrDefault()?.PrimaTotal ?? 0;
        var primaNetaReferencia = t.ComponentesPrimas.FirstOrDefault()?.PrimaNeta ?? 0;
        var totalSuperintendencia = t.ComponentesPrimas
            .Where(x => x.CmpEsPrincipal == (short)1)
            .Sum(x => x.Total ?? 0);
        var netoRepartir = primaNetaReferencia != 0 ? primaNetaReferencia : sumVentaTotal - totalSuperintendencia;

        var planesVendidos = t.SubDetalleDiario.Sum(x => x.PlanesVendido);
        var cobrosPrimera = t.PrimerPago.Sum(x => x.Cantidad);
        var cobrosSegunda = t.SegundoPago.Sum(x => x.Cantidad);
        var cobrosRealizados = cobrosPrimera + cobrosSegunda;
        var noRealizados = t.CobrosNoRealizados.Sum(x => x.Cantidad);

        var filaInicioBloques = fila;
        var filaFinResumen = EscribirBloqueResumenValores(ws, filaInicioBloques, ventaSinDevoluciones, sumDevoluciones, sumVentaTotal, totalSuperintendencia, netoRepartir);
        var filaFinDesglose = EscribirBloqueDesgloseCobros(
            ws,
            filaInicioBloques,
            new MetricasDesgloseCobrosExcel(
                cuerpo.FechaDesdeTexto,
                cuerpo.FechaHastaTexto,
                planesVendidos,
                cobrosPrimera,
                cobrosSegunda,
                cobrosRealizados,
                noRealizados));

        fila = Math.Max(filaFinResumen, filaFinDesglose) + 2;

        EscribirTablaDistribucionPrimas(ws, fila, t.ComponentesPrimas, primaTotalReferencia, primaNetaReferencia);

        ws.Columns().AdjustToContents();
        AplicarAnchoMinimoColumnasImportesDistribucion(ws);
    }

    /// <summary>
    /// Ensancha las columnas de importes y porcentajes de la tabla de distribución (DEBE hasta % PRIMA NETA).
    /// </summary>
    private static void AplicarAnchoMinimoColumnasImportesDistribucion(IXLWorksheet ws)
    {
        for (var col = ColumnaInicio + 1; col <= UltimaColumnaTabla; col++)
        {
            var columna = ws.Column(col);
            if (columna.Width < AnchoMinimoColumnasImportes)
                columna.Width = AnchoMinimoColumnasImportes;
        }
    }

    private static int EscribirBloqueResumenValores(
        IXLWorksheet ws,
        int filaInicio,
        decimal ventaSinDevoluciones,
        decimal devoluciones,
        decimal ventaTotal,
        decimal superintendencia,
        decimal netoRepartir)
    {
        var fila = filaInicio;
        AplicarEncabezadoTarjeta(ws, fila, ColumnaInicio, ColumnaInicio + 1, "Resumen de valores");
        fila++;

        fila = EscribirFilaEtiquetaMonto(ws, fila, ColumnaInicio, "VENTA TOTAL SIN DEVOLUCIONES", ventaSinDevoluciones, ColorAzulOscuro, false);
        fila = EscribirFilaEtiquetaMonto(ws, fila, ColumnaInicio, "DEVOLUCIONES", devoluciones, ColorRojo, false);
        fila++;
        ws.Range(fila, ColumnaInicio, fila, ColumnaInicio + 1).Style.Border.BottomBorder = XLBorderStyleValues.Thin;
        ws.Range(fila, ColumnaInicio, fila, ColumnaInicio + 1).Style.Border.BottomBorderColor = XLColor.LightGray;
        fila++;

        fila = EscribirFilaEtiquetaMonto(ws, fila, ColumnaInicio, "VENTA TOTAL", ventaTotal, ColorAzulTextoValor, true);
        fila = EscribirFilaEtiquetaMonto(ws, fila, ColumnaInicio, "SUPERINTENDENCIA DE BANCOS", superintendencia, ColorRojo, false);
        fila++;

        var celdaNetoEtiqueta = ws.Cell(fila, ColumnaInicio);
        celdaNetoEtiqueta.Value = "NETO A REPARTIR";
        celdaNetoEtiqueta.Style.Font.Bold = true;
        celdaNetoEtiqueta.Style.Font.FontColor = ColorVerdeNeto;
        celdaNetoEtiqueta.Style.Fill.BackgroundColor = ColorVerdeFondoNeto;
        var celdaNetoValor = ws.Cell(fila, ColumnaInicio + 1);
        celdaNetoValor.Value = netoRepartir;
        celdaNetoValor.Style.NumberFormat.Format = FormatoDecimal;
        celdaNetoValor.Style.Font.Bold = true;
        celdaNetoValor.Style.Font.FontColor = ColorVerdeNeto;
        celdaNetoValor.Style.Fill.BackgroundColor = ColorVerdeFondoNeto;
        celdaNetoValor.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        ws.Range(fila, ColumnaInicio, fila, ColumnaInicio + 1).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        ws.Range(fila, ColumnaInicio, fila, ColumnaInicio + 1).Style.Border.OutsideBorderColor = ColorVerdeNeto;
        fila++;

        return fila;
    }

    private static int EscribirBloqueDesgloseCobros(IXLWorksheet ws, int filaInicio, MetricasDesgloseCobrosExcel m)
    {
        var fila = filaInicio;
        AplicarEncabezadoTarjeta(ws, fila, ColumnaBloqueDesglose, ColumnaBloqueDesglose + 2, "Desglose de cobros");
        fila++;

        var textoPeriodo = FormatearTextoPeriodo(m.FechaDesdeTexto, m.FechaHastaTexto);
        ws.Cell(fila, ColumnaBloqueDesglose).Value = "PERÍODO";
        ws.Cell(fila, ColumnaBloqueDesglose).Style.Font.Bold = true;
        ws.Cell(fila, ColumnaBloqueDesglose + 1).Value = textoPeriodo;
        ws.Range(fila, ColumnaBloqueDesglose + 1, fila, ColumnaBloqueDesglose + 2).Merge();
        fila++;

        ws.Cell(fila, ColumnaBloqueDesglose).Value = "TARIFAS";
        ws.Cell(fila, ColumnaBloqueDesglose).Style.Font.Bold = true;
        ws.Cell(fila, ColumnaBloqueDesglose + 1).Value = "";
        ws.Cell(fila, ColumnaBloqueDesglose + 1).Style.Font.FontColor = ColorAzulTextoValor;
        fila++;

        ws.Cell(fila, ColumnaBloqueDesglose).Value = "N° PAGOS";
        ws.Cell(fila, ColumnaBloqueDesglose).Style.Font.Bold = true;
        ws.Cell(fila, ColumnaBloqueDesglose + 1).Value = m.CobrosRealizados;
        ws.Cell(fila, ColumnaBloqueDesglose + 1).Style.Font.FontColor = ColorAzulTextoValor;
        fila++;
        fila++;

        ws.Range(fila, ColumnaBloqueDesglose, fila, ColumnaBloqueDesglose + 2).Style.Border.BottomBorder = XLBorderStyleValues.Thin;
        ws.Range(fila, ColumnaBloqueDesglose, fila, ColumnaBloqueDesglose + 2).Style.Border.BottomBorderColor = XLColor.LightGray;
        fila++;

        fila = EscribirFilaEtiquetaEntero(ws, fila, ColumnaBloqueDesglose, "Planes vendidos en el período", m.PlanesVendidos, ColorAzulTextoValor);
        fila = EscribirFilaEtiquetaEntero(ws, fila, ColumnaBloqueDesglose, "Cobros 1ra. cuota", m.CobrosPrimera, ColorAzulTextoValor);
        fila = EscribirFilaEtiquetaEntero(ws, fila, ColumnaBloqueDesglose, "Cobros a partir de la 2da. cuota", m.CobrosSegunda, ColorAzulTextoValor);

        var etiquetaCobrosPeriodo = $"Cobros realizados {ObtenerEtiquetaMesDesdeFecha(m.FechaHastaTexto)}";
        fila = EscribirFilaEtiquetaEntero(ws, fila, ColumnaBloqueDesglose, etiquetaCobrosPeriodo, m.CobrosRealizados, ColorAzulTextoValor);
        fila = EscribirFilaEtiquetaEntero(ws, fila, ColumnaBloqueDesglose, "Cobros no realizados", m.NoRealizados, ColorRojo);
        return fila;
    }

    private static string FormatearTextoPeriodo(string? fechaDesdeTexto, string fechaHastaTexto)
    {
        var hasta = ParsearFechaFlexible(fechaHastaTexto);
        var desde = string.IsNullOrWhiteSpace(fechaDesdeTexto) ? null : ParsearFechaFlexible(fechaDesdeTexto);
        if (hasta is null)
            return $"Mensual — hasta {fechaHastaTexto}";

        if (desde is null)
            return $"Mensual — mes {hasta:yyyy-MM} (fecha hasta {hasta:yyyy-MM-dd})";

        return $"Mensual Desde {desde:yyyy-MM-dd} - Hasta {hasta:yyyy-MM-dd}";
    }

    private static DateTime? ParsearFechaFlexible(string texto)
    {
        if (DateTime.TryParseExact(texto.Trim(), FormatoFecha, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
            return d;
        if (DateTime.TryParse(texto, CultureInfo.GetCultureInfo("es-EC"), DateTimeStyles.None, out d))
            return d;
        return null;
    }

    private static string ObtenerEtiquetaMesDesdeFecha(string fechaHastaTexto)
    {
        var fecha = ParsearFechaFlexible(fechaHastaTexto);
        if (fecha is null)
            return "período";

        var mes = CultureInfo.GetCultureInfo("es-ES").DateTimeFormat.GetMonthName(fecha.Value.Month);
        if (string.IsNullOrEmpty(mes))
            return "período";

        return char.ToUpper(mes[0], CultureInfo.GetCultureInfo("es-ES")) + mes[1..];
    }

    private static void AplicarEncabezadoTarjeta(IXLWorksheet ws, int fila, int colDesde, int colHasta, string titulo)
    {
        var rango = ws.Range(fila, colDesde, fila, colHasta);
        rango.Merge();
        rango.Value = titulo;
        rango.Style.Fill.BackgroundColor = ColorAzulCabeceraTarjeta;
        rango.Style.Font.FontColor = ColorBlanco;
        rango.Style.Font.Bold = true;
        rango.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        rango.Style.Alignment.Indent = 1;
    }

    private static int EscribirFilaEtiquetaMonto(
        IXLWorksheet ws,
        int fila,
        int colEtiqueta,
        string etiqueta,
        decimal monto,
        XLColor colorValor,
        bool negritaValor)
    {
        ws.Cell(fila, colEtiqueta).Value = etiqueta;
        var c = ws.Cell(fila, colEtiqueta + 1);
        c.Value = monto;
        c.Style.NumberFormat.Format = FormatoDecimal;
        c.Style.Font.FontColor = colorValor;
        c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        if (negritaValor)
            c.Style.Font.Bold = true;
        return fila + 1;
    }

    private static int EscribirFilaEtiquetaEntero(
        IXLWorksheet ws,
        int fila,
        int colEtiqueta,
        string etiqueta,
        int valor,
        XLColor colorValor)
    {
        ws.Cell(fila, colEtiqueta).Value = etiqueta;
        var c = ws.Cell(fila, colEtiqueta + 1);
        c.Value = valor;
        c.Style.Font.FontColor = colorValor;
        c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        return fila + 1;
    }

    private static void EscribirTablaDistribucionPrimas(
        IXLWorksheet ws,
        int filaInicio,
        List<TarifaPlanProductoComponentesPrimasItemDto> filas,
        decimal primaTotal,
        decimal primaNeta)
    {
        var fila = filaInicio;
        ws.Range(fila, ColumnaInicio, fila, UltimaColumnaTabla).Merge();
        ws.Cell(fila, ColumnaInicio).Value = "Distribución de primas y componentes";
        ws.Cell(fila, ColumnaInicio).Style.Font.Bold = true;
        ws.Cell(fila, ColumnaInicio).Style.Font.FontSize = 12;
        fila++;

        var encabezados = new[]
        {
            "EMPRESA / RUBRO", "DEBE", "HABER", "SUBTOTAL DEBE", "SUBTOTAL HABER", "TOTAL", "% PRIMA NETA"
        };

        for (var i = 0; i < encabezados.Length; i++)
        {
            var celda = ws.Cell(fila, ColumnaInicio + i);
            celda.Value = encabezados[i];
            celda.Style.Font.Bold = true;
            celda.Style.Font.FontColor = ColorBlanco;
            celda.Style.Fill.BackgroundColor = ColorAzulOscuro;
            celda.Style.Alignment.Horizontal = i == 0
                ? XLAlignmentHorizontalValues.Left
                : XLAlignmentHorizontalValues.Right;
        }

        ws.Row(fila).Height = 22;
        fila++;

        if (filas.Count == 0)
        {
            ws.Cell(fila, ColumnaInicio).Value = "Sin datos de componentes para el período.";
            return;
        }

        fila = EscribirFilaBannerPrima(ws, fila, "PRIMA TOTAL", primaTotal, 0, primaTotal);

        var grupos = filas
            .GroupBy(x => x.NombreEmpresaComponente ?? string.Empty)
            .OrderBy(g => g.Key)
            .ToList();

        var gruposSuper = grupos.Where(g => EsGrupoSuperintendencia(g.Key)).ToList();
        var gruposResto = grupos.Where(g => !EsGrupoSuperintendencia(g.Key)).ToList();

        if (gruposSuper.Count > 0)
        {
            foreach (var grupo in gruposSuper)
                fila = EscribirGrupoEmpresaRubro(ws, fila, grupo, primaNeta);

            fila = EscribirFilaBannerPrima(ws, fila, "PRIMA NETA", primaNeta, 0, primaNeta);
        }
        else
        {
            fila = EscribirFilaBannerPrima(ws, fila, "PRIMA NETA", primaNeta, 0, primaNeta);
        }

        foreach (var grupo in gruposResto)
            fila = EscribirGrupoEmpresaRubro(ws, fila, grupo, primaNeta);

        var rangoTabla = ws.Range(filaInicio + 1, ColumnaInicio, fila - 1, UltimaColumnaTabla);
        rangoTabla.SetAutoFilter();
    }

    private static bool EsGrupoSuperintendencia(string nombreEmpresa) =>
        nombreEmpresa.Contains("Superintendencia", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Fila tipo PRIMA TOTAL / PRIMA NETA: DEBE, HABER y TOTAL con importe; subtotales y % como guion.
    /// </summary>
    private static int EscribirFilaBannerPrima(
        IXLWorksheet ws,
        int fila,
        string etiqueta,
        decimal debe,
        decimal haber,
        decimal total)
    {
        ws.Cell(fila, ColumnaInicio).Value = etiqueta;
        ws.Cell(fila, ColumnaInicio).Style.Font.Bold = true;

        EscribirMontoOCeldaGuion(ws, fila, ColumnaInicio + 1, debe);
        EscribirMontoOCeldaGuion(ws, fila, ColumnaInicio + 2, haber);
        ws.Cell(fila, ColumnaInicio + 3).Value = Guion;
        ws.Cell(fila, ColumnaInicio + 4).Value = Guion;
        EscribirMontoOCeldaGuion(ws, fila, ColumnaInicio + 5, total);
        ws.Cell(fila, ColumnaInicio + 6).Value = Guion;
        ws.Cell(fila, ColumnaInicio + 6).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

        for (var c = ColumnaInicio; c <= UltimaColumnaTabla; c++)
        {
            ws.Cell(fila, c).Style.Fill.BackgroundColor = ColorAzulCabeceraTarjeta;
            ws.Cell(fila, c).Style.Font.FontColor = ColorBlanco;
            if (c > ColumnaInicio)
                ws.Cell(fila, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        }

        ws.Cell(fila, ColumnaInicio).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

        return fila + 1;
    }

    private static int EscribirGrupoEmpresaRubro(
        IXLWorksheet ws,
        int fila,
        IGrouping<string, TarifaPlanProductoComponentesPrimasItemDto> grupo,
        decimal primaNetaReferencia)
    {
        var sumDebe = grupo.Sum(x => x.TotalDebe ?? 0);
        var sumHaber = grupo.Sum(x => x.TotalHaber ?? 0);
        var sumTotal = grupo.Sum(x => x.Total ?? 0);
        var porcentajePadre = primaNetaReferencia != 0 ? (sumTotal / primaNetaReferencia) * 100m : (decimal?)null;

        ws.Cell(fila, ColumnaInicio).Value = grupo.Key;
        ws.Cell(fila, ColumnaInicio).Style.Font.Bold = true;
        ws.Cell(fila, ColumnaInicio).Style.Fill.BackgroundColor = ColorGrisFondoGrupo;

        ws.Cell(fila, ColumnaInicio + 1).Value = Guion;
        ws.Cell(fila, ColumnaInicio + 2).Value = Guion;
        EscribirMontoOCeldaGuion(ws, fila, ColumnaInicio + 3, sumDebe);
        EscribirMontoOCeldaGuion(ws, fila, ColumnaInicio + 4, sumHaber);
        EscribirMontoOCeldaGuion(ws, fila, ColumnaInicio + 5, sumTotal);
        EscribirPorcentajeOCeldaGuion(ws, fila, ColumnaInicio + 6, porcentajePadre);

        for (var c = ColumnaInicio; c <= UltimaColumnaTabla; c++)
            ws.Cell(fila, c).Style.Fill.BackgroundColor = ColorGrisFondoGrupo;

        AlinearMontosFila(ws, fila);
        fila++;

        var lineasConsolidadas = ConsolidarLineasDetallePorRubro(grupo, primaNetaReferencia);
        foreach (var linea in lineasConsolidadas)
        {
            ws.Cell(fila, ColumnaInicio).Value = IndentacionRubroDistribucion + linea.EtiquetaRubro;
            ws.Cell(fila, ColumnaInicio).Style.Alignment.Indent = 1;

            EscribirMontoOCeldaGuion(ws, fila, ColumnaInicio + 1, linea.Debe);
            EscribirMontoOCeldaGuion(ws, fila, ColumnaInicio + 2, linea.Haber);
            ws.Cell(fila, ColumnaInicio + 3).Value = Guion;
            ws.Cell(fila, ColumnaInicio + 4).Value = Guion;
            EscribirMontoOCeldaGuion(ws, fila, ColumnaInicio + 5, linea.Total);
            EscribirPorcentajeOCeldaGuion(ws, fila, ColumnaInicio + 6, linea.PorcentajePrimaNeta);

            AlinearMontosFila(ws, fila);
            fila++;
        }

        return fila;
    }

    /// <summary>
    /// Agrupa las líneas de detalle por rubro (<c>CmpComponenteTarifa</c>, trim y sin distinguir mayúsculas)
    /// para el Excel sin alterar el origen desagregado del caso de uso.
    /// </summary>
    private static List<LineaDistribucionRubroConsolidada> ConsolidarLineasDetallePorRubro(
        IGrouping<string, TarifaPlanProductoComponentesPrimasItemDto> grupoEmpresa,
        decimal primaNetaReferencia)
    {
        return grupoEmpresa
            .GroupBy(ObtenerClaveNormalizadaRubro, StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .Select(g => CrearLineaConsolidadaRubro(g.ToList(), primaNetaReferencia))
            .ToList();
    }

    private static string ObtenerClaveNormalizadaRubro(TarifaPlanProductoComponentesPrimasItemDto item) =>
        (item.CmpComponenteTarifa ?? string.Empty).Trim();

    /// <summary>
    /// Suma importes por rubro; si hay una sola fila fuente conserva <c>CmpPorcentaje</c>, si hay varias recalcula respecto a la prima neta de referencia.
    /// </summary>
    private static LineaDistribucionRubroConsolidada CrearLineaConsolidadaRubro(
        List<TarifaPlanProductoComponentesPrimasItemDto> lineasMismoRubro,
        decimal primaNetaReferencia)
    {
        var debe = lineasMismoRubro.Sum(x => x.TotalDebe ?? 0);
        var haber = lineasMismoRubro.Sum(x => x.TotalHaber ?? 0);
        var total = lineasMismoRubro.Sum(x => x.Total ?? 0);

        decimal? porcentaje;
        if (lineasMismoRubro.Count == 1)
            porcentaje = lineasMismoRubro[0].CmpPorcentaje;
        else
            porcentaje = primaNetaReferencia != 0 ? (total / primaNetaReferencia) * 100m : null;

        var etiqueta = lineasMismoRubro
            .OrderBy(x => x.CmpComponenteTarifa, StringComparer.OrdinalIgnoreCase)
            .Select(x => x.CmpComponenteTarifa)
            .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x))?.Trim() ?? string.Empty;

        return new LineaDistribucionRubroConsolidada(etiqueta, debe, haber, total, porcentaje);
    }

    /// <summary>Fila de detalle de distribución tras consolidar por nombre de rubro (componente tarifa).</summary>
    private readonly record struct LineaDistribucionRubroConsolidada(
        string EtiquetaRubro,
        decimal Debe,
        decimal Haber,
        decimal Total,
        decimal? PorcentajePrimaNeta);

    private static void AlinearMontosFila(IXLWorksheet ws, int fila)
    {
        for (var c = ColumnaInicio + 1; c <= UltimaColumnaTabla; c++)
            ws.Cell(fila, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
    }

    private static void EscribirMontoOCeldaGuion(IXLWorksheet ws, int fila, int col, decimal valor, bool esGuionSiCero = false)
    {
        var celda = ws.Cell(fila, col);
        if (esGuionSiCero && valor == 0)
        {
            celda.Value = Guion;
            return;
        }

        celda.Value = valor;
        celda.Style.NumberFormat.Format = FormatoDecimal;
    }

    /// <summary>
    /// <paramref name="porcentaje"/> en puntos (ej. 3,84); en celda se muestra como porcentaje Excel.
    /// </summary>
    private static void EscribirPorcentajeOCeldaGuion(IXLWorksheet ws, int fila, int col, decimal? porcentaje)
    {
        var celda = ws.Cell(fila, col);
        if (porcentaje is null)
        {
            celda.Value = Guion;
            celda.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            return;
        }

        celda.Value = porcentaje.Value / 100m;
        celda.Style.NumberFormat.Format = "0.000%";
        celda.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
    }
}
