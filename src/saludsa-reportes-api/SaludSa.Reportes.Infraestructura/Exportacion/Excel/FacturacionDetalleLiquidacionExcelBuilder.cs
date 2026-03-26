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

    /// <summary>Ancho en columnas alineado con la cabecera estándar (<see cref="ExcelReporteBuilder"/>): 7 columnas desde la columna de inicio del contenido.</summary>
    public const int NumeroColumnasAnchoCabecera = 7;


    /// <summary>Prefijo de indentación visual para rubros bajo la fila de empresa en la tabla de distribución.</summary>
    private const string IndentacionRubroDistribucion = "    ";

    /// <summary>Valor de <c>CmpEsPrincipal</c> que identifica componentes principales (superintendencia / bloque superior).</summary>
    private const short CmpEsPrincipalValorSi = 1;

    /// <summary>Etiqueta del resumen cuando no hay ítems con <c>CmpEsPrincipal</c> = 1.</summary>
    private const string EtiquetaResumenSinComponentesPrincipales = "Sin componentes principales";

    /// <summary>Etiqueta del resumen cuando el ítem principal no trae <c>NombreEmpresaComponente</c>.</summary>
    private const string EtiquetaResumenEmpresaPrincipalSinNombre = "Empresa no informada";

    /// <summary>Ancho mínimo (unidades Excel) para columnas DEBE, HABER, subtotales, TOTAL y % PRIMA NETA.</summary>
    private const double AnchoMinimoColumnasImportes = 18;

    /// <summary>Ancho extra (unidades Excel) solo para la columna «SUBTOTAL DEBE» del encabezado de distribución.</summary>
    private const double AnchoAdicionalColumnaSubtotalDebe = 4;

    /// <summary>Tamaño de fuente (pt) para la fila «PERÍODO» y el texto del período en el desglose de cobros.</summary>
    private const int TamañoFuentePeriodoDesgloseCobros = 10;

    /// <summary>
    /// Escribe en la hoja el cuerpo del reporte (resumen, desglose y tabla de distribución). La cabecera con logos debe existir ya.
    /// </summary>
    /// <param name="columnaInicioContenido">Primera columna 1-based del bloque (2 = B, 3 = C).</param>
    public static void EscribirCuerpoEnHoja(IXLWorksheet ws, int filaInicio, FacturacionDetalleLiquidacionCuerpoHoja cuerpo, int columnaInicioContenido = 2)
    {
        ws.ShowGridLines = false;

        var colInicio = columnaInicioContenido;
        var colUltima = columnaInicioContenido + NumeroColumnasAnchoCabecera - 1;
        var colDesglose = columnaInicioContenido + 4;

        var fila = filaInicio;

        var t = cuerpo.Tablas;
        var sumDevoluciones = t.TotalesCabecera.Sum(x => x.TotalDevoluciones ?? 0);
        var sumVentaTotal = t.TotalesCabecera.Sum(x => x.VentaTotal ?? 0);
        var ventaSinDevoluciones = sumVentaTotal + sumDevoluciones;
        var devolucionesMostrarResumen = ObtenerDevolucionesParaMostrarResumen(sumDevoluciones);

        var primaTotalReferencia = t.ComponentesPrimas.FirstOrDefault()?.PrimaTotal ?? 0;
        var primaNetaReferencia = t.ComponentesPrimas.FirstOrDefault()?.PrimaNeta ?? 0;
        var filasResumenComponentePrincipal = ObtenerFilasResumenComponentesPrincipales(t.ComponentesPrimas);
        var totalDeduccionPrincipal = filasResumenComponentePrincipal.Sum(x => x.Monto);
        var netoRepartir = sumVentaTotal - totalDeduccionPrincipal;

        var planesVendidos = t.SubDetalleDiario.Sum(x => x.PlanesVendido);
        var cobrosPrimera = t.PrimerPago.Sum(x => x.Cantidad);
        var cobrosSegunda = t.SegundoPago.Sum(x => x.Cantidad);
        var cobrosRealizados = cobrosPrimera + cobrosSegunda;
        var noRealizados = t.CobrosNoRealizados.Sum(x => x.Cantidad);

        var filaInicioBloques = fila;
        var montosResumen = new MontosResumenValoresLiquidacion(
            ventaSinDevoluciones,
            devolucionesMostrarResumen,
            sumVentaTotal,
            filasResumenComponentePrincipal,
            netoRepartir);
        var filaFinResumen = EscribirBloqueResumenValores(ws, filaInicioBloques, montosResumen, colInicio);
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
                noRealizados),
            colDesglose);

        fila = Math.Max(filaFinResumen, filaFinDesglose) + 2;

        EscribirTablaDistribucionPrimas(ws, fila, t.ComponentesPrimas, primaTotalReferencia, primaNetaReferencia, colInicio, colUltima);

        ws.Columns().AdjustToContents();
        AplicarAnchoMinimoColumnasImportesDistribucion(ws, colInicio, colUltima);
        EnsancharSoloColumnaSubtotalDebe(ws, colInicio);
    }

    /// <summary>
    /// Aumenta el ancho de la columna «SUBTOTAL DEBE» (cuarta columna de la tabla de distribución).
    /// </summary>
    private static void EnsancharSoloColumnaSubtotalDebe(IXLWorksheet ws, int colInicioTabla)
    {
        var indiceColumnaSubtotalDebe = colInicioTabla + 3;
        var columna = ws.Column(indiceColumnaSubtotalDebe);
        columna.Width += AnchoAdicionalColumnaSubtotalDebe;
    }

    /// <summary>
    /// Indica si el ítem de componentes/primas es principal (<c>CmpEsPrincipal</c> = 1).
    /// </summary>
    private static bool EsComponentePrincipal(TarifaPlanProductoComponentesPrimasItemDto item) =>
        item.CmpEsPrincipal == CmpEsPrincipalValorSi;

    /// <summary>
    /// Construye las filas del resumen para ítems con <c>CmpEsPrincipal</c> = 1: una fila por <c>NombreEmpresaComponente</c> con el total agrupado (mismo criterio que el bloque PRIMA TOTAL).
    /// </summary>
    private static List<FilaResumenEtiquetaMonto> ObtenerFilasResumenComponentesPrincipales(
        List<TarifaPlanProductoComponentesPrimasItemDto> componentesPrimas)
    {
        var filasPrincipales = componentesPrimas.Where(EsComponentePrincipal).ToList();
        if (filasPrincipales.Count == 0)
        {
            return [new FilaResumenEtiquetaMonto(EtiquetaResumenSinComponentesPrincipales, 0)];
        }

        return filasPrincipales
            .GroupBy(x => x.NombreEmpresaComponente ?? string.Empty)
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .Select(g => new FilaResumenEtiquetaMonto(
                string.IsNullOrWhiteSpace(g.Key) ? EtiquetaResumenEmpresaPrincipalSinNombre : g.Key.Trim(),
                g.Sum(x => x.Total ?? 0)))
            .ToList();
    }

    /// <summary>
    /// Ensancha las columnas de importes y porcentajes de la tabla de distribución (DEBE hasta % PRIMA NETA).
    /// </summary>
    private static void AplicarAnchoMinimoColumnasImportesDistribucion(IXLWorksheet ws, int colInicio, int colUltima)
    {
        for (var col = colInicio + 1; col <= colUltima; col++)
        {
            var columna = ws.Column(col);
            if (columna.Width < AnchoMinimoColumnasImportes)
                columna.Width = AnchoMinimoColumnasImportes;
        }
    }

    /// <summary>
    /// Importes agregados del bloque «Resumen de valores» del detalle de liquidación.
    /// </summary>
    /// <param name="VentaSinDevoluciones">Venta total sin restar devoluciones (según lógica del reporte).</param>
    /// <param name="Devoluciones">Importe de devoluciones mostrado en Excel (siempre negativo o cero).</param>
    /// <param name="VentaTotal">Venta total consolidada.</param>
    /// <param name="FilasComponentePrincipalResumen">Filas de deducción: nombre de empresa (<c>NombreEmpresaComponente</c>) y total por grupo para ítems con <c>CmpEsPrincipal</c> = 1.</param>
    /// <param name="NetoRepartir">Neto a repartir: venta total menos la suma de <paramref name="FilasComponentePrincipalResumen"/>.</param>
    private readonly record struct MontosResumenValoresLiquidacion(
        decimal VentaSinDevoluciones,
        decimal Devoluciones,
        decimal VentaTotal,
        List<FilaResumenEtiquetaMonto> FilasComponentePrincipalResumen,
        decimal NetoRepartir);

    /// <summary>
    /// Etiqueta e importe de una fila del resumen (p. ej. deducción por empresa principal).
    /// </summary>
    /// <param name="Etiqueta">Texto de la primera columna.</param>
    /// <param name="Monto">Importe numérico de la segunda columna.</param>
    private readonly record struct FilaResumenEtiquetaMonto(string Etiqueta, decimal Monto);

    /// <summary>
    /// Obtiene el importe de devoluciones para la fila del resumen: siempre negativo o cero, de modo que en Excel se muestre el signo menos.
    /// </summary>
    /// <param name="sumaDesdeOrigen">Suma de totales de devolución desde el origen (cualquier signo).</param>
    /// <returns>Valor opuesto en magnitud al valor absoluto de la suma (cero si no hay devoluciones).</returns>
    private static decimal ObtenerDevolucionesParaMostrarResumen(decimal sumaDesdeOrigen) =>
        -Math.Abs(sumaDesdeOrigen);

    private static int EscribirBloqueResumenValores(
        IXLWorksheet ws,
        int filaInicio,
        MontosResumenValoresLiquidacion montos,
        int colInicio)
    {
        var fila = filaInicio;
        AplicarEncabezadoTarjeta(ws, fila, colInicio, colInicio + 1, "Resumen de valores");
        fila++;

        fila = EscribirFilaEtiquetaMonto(ws, fila, colInicio, "VENTA TOTAL SIN DEVOLUCIONES", montos.VentaSinDevoluciones, ColorAzulOscuro, false);
        fila = EscribirFilaEtiquetaMonto(ws, fila, colInicio, "DEVOLUCIONES", montos.Devoluciones, ColorRojo, false);
        fila++;
        ws.Range(fila, colInicio, fila, colInicio + 1).Style.Border.BottomBorder = XLBorderStyleValues.Thin;
        ws.Range(fila, colInicio, fila, colInicio + 1).Style.Border.BottomBorderColor = XLColor.LightGray;
        fila++;

        fila = EscribirFilaEtiquetaMonto(ws, fila, colInicio, "VENTA TOTAL", montos.VentaTotal, ColorAzulTextoValor, true);
        foreach (var filaPrincipal in montos.FilasComponentePrincipalResumen)
            fila = EscribirFilaEtiquetaMonto(ws, fila, colInicio, filaPrincipal.Etiqueta, filaPrincipal.Monto, ColorRojo, false);
        fila++;

        var celdaNetoEtiqueta = ws.Cell(fila, colInicio);
        celdaNetoEtiqueta.Value = "NETO A REPARTIR";
        celdaNetoEtiqueta.Style.Font.Bold = true;
        celdaNetoEtiqueta.Style.Font.FontColor = ColorVerdeNeto;
        celdaNetoEtiqueta.Style.Fill.BackgroundColor = ColorVerdeFondoNeto;
        var celdaNetoValor = ws.Cell(fila, colInicio + 1);
        celdaNetoValor.Value = montos.NetoRepartir;
        celdaNetoValor.Style.NumberFormat.Format = FormatoDecimal;
        celdaNetoValor.Style.Font.Bold = true;
        celdaNetoValor.Style.Font.FontColor = ColorVerdeNeto;
        celdaNetoValor.Style.Fill.BackgroundColor = ColorVerdeFondoNeto;
        celdaNetoValor.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        ws.Range(fila, colInicio, fila, colInicio + 1).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        ws.Range(fila, colInicio, fila, colInicio + 1).Style.Border.OutsideBorderColor = ColorVerdeNeto;
        fila++;

        return fila;
    }

    private static int EscribirBloqueDesgloseCobros(IXLWorksheet ws, int filaInicio, MetricasDesgloseCobrosExcel m, int colBloqueDesglose)
    {
        var fila = filaInicio;
        AplicarEncabezadoTarjeta(ws, fila, colBloqueDesglose, colBloqueDesglose + 2, "Desglose de cobros");
        fila++;

        var textoPeriodo = FormatearTextoPeriodo(m.FechaDesdeTexto, m.FechaHastaTexto);
        ws.Cell(fila, colBloqueDesglose).Value = "PERÍODO";
        ws.Cell(fila, colBloqueDesglose).Style.Font.Bold = true;
        ws.Cell(fila, colBloqueDesglose + 1).Value = textoPeriodo;
        ws.Range(fila, colBloqueDesglose + 1, fila, colBloqueDesglose + 2).Merge();
        ws.Range(fila, colBloqueDesglose, fila, colBloqueDesglose + 2).Style.Font.FontSize = TamañoFuentePeriodoDesgloseCobros;
        fila++;

        ws.Cell(fila, colBloqueDesglose).Value = "N° PAGOS";
        ws.Cell(fila, colBloqueDesglose).Style.Font.Bold = true;
        ws.Cell(fila, colBloqueDesglose + 1).Value = m.CobrosRealizados;
        ws.Cell(fila, colBloqueDesglose + 1).Style.Font.FontColor = ColorAzulTextoValor;
        fila++;
        fila++;

        ws.Range(fila, colBloqueDesglose, fila, colBloqueDesglose + 2).Style.Border.BottomBorder = XLBorderStyleValues.Thin;
        ws.Range(fila, colBloqueDesglose, fila, colBloqueDesglose + 2).Style.Border.BottomBorderColor = XLColor.LightGray;
        fila++;

        fila = EscribirFilaEtiquetaEntero(ws, fila, colBloqueDesglose, "Planes vendidos en el período", m.PlanesVendidos, ColorAzulTextoValor);
        fila = EscribirFilaEtiquetaEntero(ws, fila, colBloqueDesglose, "Cobros 1ra. cuota", m.CobrosPrimera, ColorAzulTextoValor);
        fila = EscribirFilaEtiquetaEntero(ws, fila, colBloqueDesglose, "Cobros a partir de la 2da. cuota", m.CobrosSegunda, ColorAzulTextoValor);

        var etiquetaCobrosPeriodo = $"Cobros realizados {ObtenerEtiquetaMesDesdeFecha(m.FechaHastaTexto)}";
        fila = EscribirFilaEtiquetaEntero(ws, fila, colBloqueDesglose, etiquetaCobrosPeriodo, m.CobrosRealizados, ColorAzulTextoValor);
        fila = EscribirFilaEtiquetaEntero(ws, fila, colBloqueDesglose, "Cobros no realizados", m.NoRealizados, ColorRojo);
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
        decimal primaNeta,
        int colInicio,
        int colUltima)
    {
        var fila = filaInicio;
        ws.Range(fila, colInicio, fila, colUltima).Merge();
        ws.Cell(fila, colInicio).Value = "Distribución de primas y componentes";
        ws.Cell(fila, colInicio).Style.Font.Bold = true;
        ws.Cell(fila, colInicio).Style.Font.FontSize = 12;
        ws.Cell(fila, colInicio).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        fila++;

        var encabezados = new[]
        {
            "EMPRESA / RUBRO", "DEBE", "HABER", "SUBTOTAL DEBE", "SUBTOTAL HABER", "TOTAL", "% PRIMA NETA"
        };

        for (var i = 0; i < encabezados.Length; i++)
        {
            var celda = ws.Cell(fila, colInicio + i);
            celda.Value = encabezados[i];
            celda.Style.Font.Bold = true;
            celda.Style.Font.FontColor = ColorBlanco;
            celda.Style.Fill.BackgroundColor = ColorAzulOscuro;
            celda.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }

        ws.Row(fila).Height = 22;
        fila++;

        if (filas.Count == 0)
        {
            ws.Cell(fila, colInicio).Value = "Sin datos de componentes para el período.";
            return;
        }

        var filasPrincipal = filas.Where(EsComponentePrincipal).ToList();
        var filasNoPrincipal = filas.Where(x => !EsComponentePrincipal(x)).ToList();

        fila = EscribirFilaBannerPrima(
            ws,
            fila,
            new FilaBannerPrima("PRIMA TOTAL", primaTotal, 0, primaTotal),
            colInicio,
            colUltima);

        foreach (var grupo in filasPrincipal
                     .GroupBy(x => x.NombreEmpresaComponente ?? string.Empty)
                     .OrderBy(g => g.Key))
            fila = EscribirGrupoEmpresaRubro(ws, fila, grupo, primaNeta, colInicio, colUltima);

        fila = EscribirFilaBannerPrima(
            ws,
            fila,
            new FilaBannerPrima("PRIMA NETA", primaNeta, 0, primaNeta),
            colInicio,
            colUltima);

        foreach (var grupo in filasNoPrincipal
                     .GroupBy(x => x.NombreEmpresaComponente ?? string.Empty)
                     .OrderBy(g => g.Key))
            fila = EscribirGrupoEmpresaRubro(ws, fila, grupo, primaNeta, colInicio, colUltima);

        var rangoTabla = ws.Range(filaInicio + 1, colInicio, fila - 1, colUltima);
        rangoTabla.SetAutoFilter();
    }

    /// <summary>
    /// Texto e importes de una fila banner «PRIMA TOTAL» / «PRIMA NETA» en la tabla de distribución (sin % en columna % PRIMA NETA).
    /// </summary>
    /// <param name="Etiqueta">Texto de la primera columna.</param>
    /// <param name="Debe">Valor columna DEBE.</param>
    /// <param name="Haber">Valor columna HABER.</param>
    /// <param name="Total">Valor columna TOTAL.</param>
    private readonly record struct FilaBannerPrima(
        string Etiqueta,
        decimal Debe,
        decimal Haber,
        decimal Total);

    /// <summary>
    /// Fila tipo PRIMA TOTAL / PRIMA NETA: DEBE, HABER y TOTAL con importe; subtotales y % PRIMA NETA como guion (el % solo en filas grises de empresa).
    /// </summary>
    private static int EscribirFilaBannerPrima(
        IXLWorksheet ws,
        int fila,
        FilaBannerPrima banner,
        int colInicio,
        int colUltima)
    {
        ws.Cell(fila, colInicio).Value = banner.Etiqueta;
        ws.Cell(fila, colInicio).Style.Font.Bold = true;

        EscribirMontoOCeldaGuion(ws, fila, colInicio + 1, banner.Debe);
        EscribirMontoOCeldaGuion(ws, fila, colInicio + 2, banner.Haber);
        ws.Cell(fila, colInicio + 3).Value = Guion;
        ws.Cell(fila, colInicio + 4).Value = Guion;
        EscribirMontoOCeldaGuion(ws, fila, colInicio + 5, banner.Total);
        ws.Cell(fila, colInicio + 6).Value = Guion;

        for (var c = colInicio; c <= colUltima; c++)
        {
            ws.Cell(fila, c).Style.Fill.BackgroundColor = ColorAzulCabeceraTarjeta;
            ws.Cell(fila, c).Style.Font.FontColor = ColorBlanco;
            if (c > colInicio)
                ws.Cell(fila, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        }

        ws.Cell(fila, colInicio).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        ws.Cell(fila, colInicio + 6).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

        return fila + 1;
    }

    private static int EscribirGrupoEmpresaRubro(
        IXLWorksheet ws,
        int fila,
        IGrouping<string, TarifaPlanProductoComponentesPrimasItemDto> grupo,
        decimal primaNetaReferencia,
        int colInicio,
        int colUltima)
    {
        var sumDebe = grupo.Sum(x => x.TotalDebe ?? 0);
        var sumHaber = grupo.Sum(x => x.TotalHaber ?? 0);
        var sumTotal = grupo.Sum(x => x.Total ?? 0);
        var lineasConsolidadas = ConsolidarLineasDetallePorRubro(grupo, primaNetaReferencia);
        var porcentajeGrupo = SumarPorcentajesLineasConsolidadas(lineasConsolidadas);

        ws.Cell(fila, colInicio).Value = grupo.Key;
        ws.Cell(fila, colInicio).Style.Font.Bold = true;
        ws.Cell(fila, colInicio).Style.Fill.BackgroundColor = ColorGrisFondoGrupo;

        ws.Cell(fila, colInicio + 1).Value = Guion;
        ws.Cell(fila, colInicio + 2).Value = Guion;
        EscribirMontoOCeldaGuion(ws, fila, colInicio + 3, sumDebe);
        EscribirMontoOCeldaGuion(ws, fila, colInicio + 4, sumHaber);
        EscribirMontoOCeldaGuion(ws, fila, colInicio + 5, sumTotal);
        EscribirPorcentajeOCeldaGuion(ws, fila, colInicio + 6, porcentajeGrupo);

        for (var c = colInicio; c <= colUltima; c++)
            ws.Cell(fila, c).Style.Fill.BackgroundColor = ColorGrisFondoGrupo;

        AlinearMontosFila(ws, fila, colInicio, colUltima);
        fila++;

        foreach (var linea in lineasConsolidadas)
        {
            ws.Cell(fila, colInicio).Value = IndentacionRubroDistribucion + linea.EtiquetaRubro;
            ws.Cell(fila, colInicio).Style.Alignment.Indent = 1;

            EscribirMontoOCeldaGuion(ws, fila, colInicio + 1, linea.Debe);
            EscribirMontoOCeldaGuion(ws, fila, colInicio + 2, linea.Haber);
            ws.Cell(fila, colInicio + 3).Value = Guion;
            ws.Cell(fila, colInicio + 4).Value = Guion;
            EscribirMontoOCeldaGuion(ws, fila, colInicio + 5, linea.Total);
            EscribirPorcentajeOCeldaGuion(ws, fila, colInicio + 6, linea.PorcentajePrimaNeta);

            AlinearMontosFila(ws, fila, colInicio, colUltima);
            fila++;
        }

        return fila;
    }

    /// <summary>
    /// Agrupa las líneas de detalle por rubro (<c>CmpComponenteTarifa</c>, trim y sin distinguir mayúsculas)
    /// para el Excel sin alterar el origen desagregado del caso de uso.
    /// </summary>
    /// <summary>
    /// Suma los porcentajes de prima neta de las filas de detalle consolidadas por rubro (coherente con la suma de TOTAL del grupo).
    /// </summary>
    /// <param name="lineas">Líneas ya consolidadas por <see cref="ConsolidarLineasDetallePorRubro"/>.</param>
    /// <returns>Suma en puntos porcentuales (p. ej. 3,84) o <c>null</c> si ninguna línea tiene porcentaje.</returns>
    private static decimal? SumarPorcentajesLineasConsolidadas(IReadOnlyList<LineaDistribucionRubroConsolidada> lineas)
    {
        decimal suma = 0;
        var hayAlguno = false;
        foreach (var linea in lineas)
        {
            if (linea.PorcentajePrimaNeta is { } p)
            {
                suma += p;
                hayAlguno = true;
            }
        }

        return hayAlguno ? suma : null;
    }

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

    /// <summary>Alinea a la derecha las columnas numéricas de la fila (DEBE…% PRIMA NETA).</summary>
    private static void AlinearMontosFila(IXLWorksheet ws, int fila, int colInicio, int colUltima)
    {
        for (var c = colInicio + 1; c <= colUltima; c++)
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
