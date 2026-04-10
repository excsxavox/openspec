using System.Collections.Generic;
using System.Globalization;
using ClosedXML.Excel;

namespace Reportes.Infraestructura.Exportacion.Excel;

/// <summary>
/// Construye la tabla pivot del resumen internacional (identificación, nombre, perfil, agencia, columnas por mes, total).
/// Los importes por mes son comisión (no puntos); el JSON trae una fila por mes y aquí se agrupa por vendedor.
/// </summary>
internal static class ResumenIncentivosPuntosExcelBuilder
{
    private const string FORMATO_DECIMAL = "#,##0.00";
    private const string ENCABEZADO_INCENTIVO_LINEA1 = "Incentivo";
    private const string ENCABEZADO_INCENTIVO_LINEA2 = "Mes";
    private const string CULTURA_ESPAÑOL_ES = "es-ES";
    private const string ETIQUETA_IDENTIFICACION = "Identificación";
    private const string ETIQUETA_NOMBRE = "Nombre";
    private const string ETIQUETA_PERFIL = "Perfil";
    private const string ETIQUETA_AGENCIA = "Agencia";
    private const string ETIQUETA_TOTAL = "Total";
    private const string ETIQUETA_TOTALES = "Totales";
    private const int CANTIDAD_COLUMNAS_FIJAS = 4;
    private const double ANCHO_COLUMNA_FIJA_DATOS = 22;
    private const double ANCHO_COLUMNA_PERIODO_MES = 13;
    private const double ANCHO_COLUMNA_SUMA_TOTAL = 14;
    /// <summary>Altura de la fila de encabezados de tabla (tres líneas en columnas de mes).</summary>
    private const double AlturaFilaEncabezadosTablaPt = 54;

    private static readonly XLColor ColorAzulCabecera = XLColor.FromHtml("#0073cf");
    private static readonly XLColor ColorBlanco = XLColor.White;

    /// <summary>Número mínimo de columnas de ancho para fusionar cabecera corporativa (alineado con otros reportes).</summary>
    public const int NumeroColumnasAnchoCabeceraMinimo = 7;

    /// <summary>
    /// Escribe encabezados de tabla y filas pivot en la hoja.
    /// </summary>
    /// <param name="ws">Hoja destino.</param>
    /// <param name="filaInicio">Fila 1-based del encabezado de columnas de datos.</param>
    /// <param name="columnaInicio">Columna 1-based de inicio del contenido.</param>
    /// <param name="mesesOrdenados">Meses (año, mes) en orden cronológico.</param>
    /// <param name="filas">Una fila por vendedor con comisiones por mes.</param>
    /// <returns>Última fila 1-based escrita (incluye fila de totales si hay columnas de mes).</returns>
    public static int EscribirTablaPivot(
        IXLWorksheet ws,
        int filaInicio,
        int columnaInicio,
        IReadOnlyList<(int Anio, int Mes)> mesesOrdenados,
        IReadOnlyList<FilaPivotResumenIncentivosPuntos> filas)
    {
        var culturaEs = new CultureInfo(CULTURA_ESPAÑOL_ES);
        var fila = EscribirEncabezadosTablaPivot(ws, filaInicio, columnaInicio, mesesOrdenados, culturaEs);
        fila = EscribirFilasCuerpoTablaPivot(ws, fila, columnaInicio, mesesOrdenados, filas);
        if (filas.Count > 0 && mesesOrdenados.Count > 0)
            fila = EscribirFilaTotalesTablaPivot(ws, fila, columnaInicio, mesesOrdenados, filas);

        AjustarAnchosColumnasTabla(ws, columnaInicio, mesesOrdenados.Count);

        var ultimaFilaTabla = fila - 1;
        var ultimaColumnaTabla = columnaInicio + CANTIDAD_COLUMNAS_FIJAS + mesesOrdenados.Count;
        AplicarBordesNegrosRangoTabla(ws, filaInicio, columnaInicio, ultimaFilaTabla, ultimaColumnaTabla);

        return ultimaFilaTabla;
    }

    private static int EscribirEncabezadosTablaPivot(
        IXLWorksheet ws,
        int fila,
        int columnaInicio,
        IReadOnlyList<(int Anio, int Mes)> mesesOrdenados,
        CultureInfo culturaEs)
    {
        var col = columnaInicio;
        var etiquetasFijas = new[] { ETIQUETA_IDENTIFICACION, ETIQUETA_NOMBRE, ETIQUETA_PERFIL, ETIQUETA_AGENCIA };
        foreach (var etiqueta in etiquetasFijas)
        {
            var c = ws.Cell(fila, col++);
            c.Value = etiqueta;
            AplicarEstiloCabeceraColumna(c);
        }

        foreach (var (anio, mes) in mesesOrdenados)
        {
            var c = ws.Cell(fila, col++);
            var nombreMes = culturaEs.DateTimeFormat.GetMonthName(mes).ToUpperInvariant();
            c.Value = $"{ENCABEZADO_INCENTIVO_LINEA1}\n{ENCABEZADO_INCENTIVO_LINEA2}\n{nombreMes} - {anio}";
            AplicarEstiloCabeceraColumnaMesMultilinea(c);
        }

        var celdaTotal = ws.Cell(fila, col);
        celdaTotal.Value = ETIQUETA_TOTAL;
        AplicarEstiloCabeceraColumna(celdaTotal);

        ws.Row(fila).Height = AlturaFilaEncabezadosTablaPt;
        return fila + 1;
    }

    private static int EscribirFilasCuerpoTablaPivot(
        IXLWorksheet ws,
        int fila,
        int columnaInicio,
        IReadOnlyList<(int Anio, int Mes)> mesesOrdenados,
        IReadOnlyList<FilaPivotResumenIncentivosPuntos> filas)
    {
        foreach (var fp in filas)
        {
            var col = columnaInicio;
            EscribirCeldaTexto(ws, fila, col++, fp.Identificacion, ColorBlanco, wrapText: true);
            EscribirCeldaTexto(ws, fila, col++, fp.Nombre, ColorBlanco, wrapText: true);
            EscribirCeldaTexto(ws, fila, col++, fp.Perfil, ColorBlanco, wrapText: true);
            EscribirCeldaTexto(ws, fila, col++, fp.Agencia, ColorBlanco, wrapText: true);

            foreach (var claveMes in mesesOrdenados)
            {
                var valor = ObtenerComision(fp.ComisionesPorMes, claveMes);
                var celda = ws.Cell(fila, col++);
                celda.Value = valor;
                AplicarEstiloCeldaMoneda(celda, ColorBlanco, negrita: false);
            }

            var cTot = ws.Cell(fila, col);
            cTot.Value = fp.Total;
            AplicarEstiloCeldaMoneda(cTot, ColorBlanco, negrita: true);

            fila++;
        }

        return fila;
    }

    private static int EscribirFilaTotalesTablaPivot(
        IXLWorksheet ws,
        int fila,
        int columnaInicio,
        IReadOnlyList<(int Anio, int Mes)> mesesOrdenados,
        IReadOnlyList<FilaPivotResumenIncentivosPuntos> filas)
    {
        var col = columnaInicio;
        for (var i = 0; i < CANTIDAD_COLUMNAS_FIJAS; i++)
        {
            var c = ws.Cell(fila, col++);
            c.Value = i == 0 ? ETIQUETA_TOTALES : string.Empty;
            c.Style.Font.Bold = true;
            c.Style.Fill.BackgroundColor = ColorAzulCabecera;
            c.Style.Font.FontColor = ColorBlanco;
        }

        foreach (var claveMes in mesesOrdenados)
        {
            var sumaMes = SumarComisionMes(filas, claveMes);
            var c = ws.Cell(fila, col++);
            c.Value = sumaMes;
            AplicarEstiloCeldaMoneda(c, ColorAzulCabecera, negrita: true);
            c.Style.Font.FontColor = ColorBlanco;
        }

        var sumaTotal = filas.Sum(f => f.Total);
        var cT = ws.Cell(fila, col);
        cT.Value = sumaTotal;
        AplicarEstiloCeldaMoneda(cT, ColorAzulCabecera, negrita: true);
        cT.Style.Font.FontColor = ColorBlanco;
        return fila + 1;
    }

    private static decimal ObtenerComision(
        Dictionary<(int Anio, int Mes), decimal> comisionesPorMes,
        (int Anio, int Mes) clave) =>
        comisionesPorMes.TryGetValue(clave, out var v) ? v : 0m;

    private static decimal SumarComisionMes(
        IReadOnlyList<FilaPivotResumenIncentivosPuntos> filas,
        (int Anio, int Mes) claveMes) =>
        filas.Sum(f => ObtenerComision(f.ComisionesPorMes, claveMes));

    private static void AplicarEstiloCeldaMoneda(IXLCell celda, XLColor fondo, bool negrita)
    {
        celda.Style.NumberFormat.Format = FORMATO_DECIMAL;
        celda.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        celda.Style.Fill.BackgroundColor = fondo;
        if (negrita)
            celda.Style.Font.Bold = true;
    }

    private static void AjustarAnchosColumnasTabla(IXLWorksheet ws, int columnaInicio, int cantidadMeses)
    {
        var ultimaColumna = columnaInicio + CANTIDAD_COLUMNAS_FIJAS + cantidadMeses;
        for (var col = columnaInicio; col <= ultimaColumna; col++)
        {
            if (col <= columnaInicio + CANTIDAD_COLUMNAS_FIJAS - 1)
                ws.Column(col).Width = ANCHO_COLUMNA_FIJA_DATOS;
            else if (col < ultimaColumna)
                ws.Column(col).Width = ANCHO_COLUMNA_PERIODO_MES;
            else
                ws.Column(col).Width = ANCHO_COLUMNA_SUMA_TOTAL;
        }
    }

    /// <summary>
    /// Calcula el ancho en columnas del cuerpo para fusionar cabecera corporativa.
    /// </summary>
    public static int CalcularNumeroColumnasAnchoCabecera(int cantidadMeses) =>
        Math.Max(NumeroColumnasAnchoCabeceraMinimo, CANTIDAD_COLUMNAS_FIJAS + cantidadMeses + 1);

    private static void AplicarEstiloCabeceraColumna(IXLCell c)
    {
        c.Style.Font.Bold = true;
        c.Style.Fill.BackgroundColor = ColorAzulCabecera;
        c.Style.Font.FontColor = ColorBlanco;
        c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        c.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
    }

    /// <summary>Cabecera de mes o total: varias líneas con ajuste de texto (misma línea visual que reportes de referencia).</summary>
    private static void AplicarEstiloCabeceraColumnaMesMultilinea(IXLCell c)
    {
        AplicarEstiloCabeceraColumna(c);
        c.Style.Alignment.WrapText = true;
    }

    private static void EscribirCeldaTexto(IXLWorksheet ws, int fila, int col, string? texto, XLColor fondo, bool wrapText = false)
    {
        var c = ws.Cell(fila, col);
        c.Value = texto ?? string.Empty;
        c.Style.Fill.BackgroundColor = fondo;
        c.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        if (wrapText)
            c.Style.Alignment.WrapText = true;
    }

    private static void AplicarBordesNegrosRangoTabla(
        IXLWorksheet ws,
        int filaInicio,
        int columnaInicio,
        int filaFin,
        int columnaFin)
    {
        if (filaFin < filaInicio || columnaFin < columnaInicio)
            return;
        var rango = ws.Range(filaInicio, columnaInicio, filaFin, columnaFin);
        rango.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        rango.Style.Border.InsideBorderColor = XLColor.Black;
        rango.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        rango.Style.Border.OutsideBorderColor = XLColor.Black;
    }
}

/// <summary>
/// Fila agregada por vendedor para el Excel de resumen internacional.
/// </summary>
internal sealed class FilaPivotResumenIncentivosPuntos
{
    /// <summary>Inicializa una fila pivot.</summary>
    public FilaPivotResumenIncentivosPuntos(
        string identificacion,
        string nombre,
        string perfil,
        string agencia,
        Dictionary<(int Anio, int Mes), decimal> comisionesPorMes,
        decimal total)
    {
        Identificacion = identificacion;
        Nombre = nombre;
        Perfil = perfil;
        Agencia = agencia;
        ComisionesPorMes = comisionesPorMes;
        Total = total;
    }

    /// <summary>Identificación del vendedor.</summary>
    public string Identificacion { get; }

    /// <summary>Nombre del vendedor.</summary>
    public string Nombre { get; }

    /// <summary>Perfil (nombre desde JSON; sin relleno con código de filtro).</summary>
    public string Perfil { get; }

    /// <summary>Texto de agencia(s).</summary>
    public string Agencia { get; }

    /// <summary>Comisión por (año, mes).</summary>
    public Dictionary<(int Anio, int Mes), decimal> ComisionesPorMes { get; }

    /// <summary>Suma de comisiones en los meses mostrados.</summary>
    public decimal Total { get; }
}
