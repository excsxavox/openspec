using System.Globalization;
using ClosedXML.Excel;

namespace Reportes.Infraestructura.Exportacion.Excel;

/// <summary>
/// Construye la tabla pivot del resumen internacional (identificación, nombre, perfil, agencia, columnas por mes, total).
/// Los importes por mes son comisión (no puntos); el JSON trae una fila por mes y aquí se agrupa por vendedor.
/// </summary>
internal static class ResumenIncentivosInternacionalExcelBuilder
{
    private const string FormatoDecimal = "#,##0.00";
    private const string EncabezadoIncentivoLinea1 = "Incentivo";
    private const string EncabezadoIncentivoLinea2 = "Mes";
    private const double AnchoColumnaIdentificacion = 34;
    private const double AnchoColumnaNombre = 42;
    private const double AnchoColumnaPerfil = 34;
    private const double AnchoColumnaAgencia = 50;
    private const double AnchoColumnaMesIncentivo = 18;
    private const double AnchoColumnaTotal = 15;
    /// <summary>Altura de la fila de encabezados de tabla (tres líneas en columnas de mes).</summary>
    private const double AlturaFilaEncabezadosTablaPt = 54;

    private static readonly XLColor ColorAzulCabecera = XLColor.FromHtml("#0073cf");
    private static readonly XLColor ColorBlanco = XLColor.White;
    private static readonly XLColor ColorGrisFilaAlterna = XLColor.FromHtml("#F2F2F2");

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
        IReadOnlyList<FilaPivotResumenIncentivosInternacional> filas)
    {
        var culturaEs = new CultureInfo("es-ES");
        var col = columnaInicio;
        var fila = filaInicio;

        var etiquetasFijas = new[] { "Identificación", "Nombre", "Perfil", "Agencia" };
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
            c.Value = $"{EncabezadoIncentivoLinea1}\n{EncabezadoIncentivoLinea2}\n{nombreMes} - {anio}";
            AplicarEstiloCabeceraColumnaMesMultilinea(c);
        }

        var celdaTotal = ws.Cell(fila, col);
        celdaTotal.Value = "Total";
        AplicarEstiloCabeceraColumna(celdaTotal);

        ws.Row(fila).Height = AlturaFilaEncabezadosTablaPt;

        fila++;
        var indiceFila = 0;
        foreach (var fp in filas)
        {
            col = columnaInicio;
            var fondoAlterno = indiceFila % 2 == 1 ? ColorGrisFilaAlterna : XLColor.White;
            EscribirCeldaTexto(ws, fila, col++, fp.Identificacion, fondoAlterno, wrapText: true);
            EscribirCeldaTexto(ws, fila, col++, fp.Nombre, fondoAlterno, wrapText: true);
            EscribirCeldaTexto(ws, fila, col++, fp.Perfil, fondoAlterno, wrapText: true);
            EscribirCeldaTexto(ws, fila, col++, fp.Agencia, fondoAlterno, wrapText: true);

            foreach (var (anio, mes) in mesesOrdenados)
            {
                var clave = (anio, mes);
                var valor = fp.ComisionesPorMes.TryGetValue(clave, out var v) ? v : 0m;
                var celda = ws.Cell(fila, col++);
                celda.Value = valor;
                celda.Style.NumberFormat.Format = FormatoDecimal;
                celda.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                celda.Style.Fill.BackgroundColor = fondoAlterno;
            }

            var cTot = ws.Cell(fila, col);
            cTot.Value = fp.Total;
            cTot.Style.NumberFormat.Format = FormatoDecimal;
            cTot.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            cTot.Style.Fill.BackgroundColor = fondoAlterno;
            cTot.Style.Font.Bold = true;

            fila++;
            indiceFila++;
        }

        if (filas.Count > 0 && mesesOrdenados.Count > 0)
        {
            col = columnaInicio;
            for (var i = 0; i < 4; i++)
            {
                var c = ws.Cell(fila, col++);
                c.Value = i == 0 ? "Totales" : string.Empty;
                c.Style.Font.Bold = true;
                c.Style.Fill.BackgroundColor = ColorAzulCabecera;
                c.Style.Font.FontColor = ColorBlanco;
            }

            for (var mi = 0; mi < mesesOrdenados.Count; mi++)
            {
                var sumaMes = filas.Sum(f =>
                {
                    var (y, m) = mesesOrdenados[mi];
                    return f.ComisionesPorMes.TryGetValue((y, m), out var x) ? x : 0m;
                });
                var c = ws.Cell(fila, col++);
                c.Value = sumaMes;
                c.Style.NumberFormat.Format = FormatoDecimal;
                c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                c.Style.Font.Bold = true;
                c.Style.Fill.BackgroundColor = ColorAzulCabecera;
                c.Style.Font.FontColor = ColorBlanco;
            }

            var sumaTotal = filas.Sum(f => f.Total);
            var cT = ws.Cell(fila, col);
            cT.Value = sumaTotal;
            cT.Style.NumberFormat.Format = FormatoDecimal;
            cT.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            cT.Style.Font.Bold = true;
            cT.Style.Fill.BackgroundColor = ColorAzulCabecera;
            cT.Style.Font.FontColor = ColorBlanco;
            fila++;
        }

        AjustarAnchosColumnasTabla(ws, columnaInicio, mesesOrdenados.Count);

        return fila - 1;
    }

    private static void AjustarAnchosColumnasTabla(IXLWorksheet ws, int columnaInicio, int cantidadMeses)
    {
        var ultimaColumna = columnaInicio + 4 + cantidadMeses + 1 - 1;
        for (var col = columnaInicio; col <= ultimaColumna; col++)
        {
            if (col <= columnaInicio + 3)
                ws.Column(col).Width = 22;
            else if (col < ultimaColumna)
                ws.Column(col).Width = 13;
            else
                ws.Column(col).Width = 14;
        }
    }

    /// <summary>
    /// Calcula el ancho en columnas del cuerpo para fusionar cabecera corporativa.
    /// </summary>
    public static int CalcularNumeroColumnasAnchoCabecera(int cantidadMeses) =>
        Math.Max(NumeroColumnasAnchoCabeceraMinimo, 4 + cantidadMeses + 1);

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
}

/// <summary>
/// Fila agregada por vendedor para el Excel de resumen internacional.
/// </summary>
internal sealed class FilaPivotResumenIncentivosInternacional
{
    /// <summary>Inicializa una fila pivot.</summary>
    public FilaPivotResumenIncentivosInternacional(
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

    /// <summary>Perfil (nombre o código).</summary>
    public string Perfil { get; }

    /// <summary>Texto de agencia(s).</summary>
    public string Agencia { get; }

    /// <summary>Comisión por (año, mes).</summary>
    public Dictionary<(int Anio, int Mes), decimal> ComisionesPorMes { get; }

    /// <summary>Suma de comisiones en los meses mostrados.</summary>
    public decimal Total { get; }
}
