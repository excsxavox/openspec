using ClosedXML.Excel;
using Reportes.Aplicacion.Contratos;

namespace Reportes.Infraestructura.Exportacion.Excel;

/// <summary>
/// Construye la tabla del detalle internacional: columnas fijas, bloques por grupo de producto del catálogo y totales.
/// </summary>
internal static class DetalleIncentivosInternacionalExcelBuilder
{
    private const string FORMATO_ENTERO = "#,##0";
    private const string ETIQUETA_IDENTIFICACION = "Identificación";
    private const string ETIQUETA_NOMBRE = "Nombre";
    private const string ETIQUETA_CARGO = "Cargo";
    private const string ETIQUETA_CODIGO_AGENTE = "Código agente";
    private const string ETIQUETA_UBICACION = "Ubicación";
    private const string ETIQUETA_PLANES_PAGADOS = "Planes pagados";
    private const string ETIQUETA_PLANES_REFACT_ANULADOS = "Planes refact./anulados";
    private const string ETIQUETA_TOTAL_PUNTOS = "Total puntos";
    private const string ETIQUETA_TOTAL_PUNTOS_DIGITALIZADOS = "Total puntos digitalizados";
    private const string ETIQUETA_TOTAL_PUNTOS_GANADOS = "Total puntos ganados";
    private const string ETIQUETA_TOTAL_PUNTOS_GANADOS_DIGITAL = "Total puntos ganados digital";
    private const int CANTIDAD_COLUMNAS_FIJAS = 5;
    private const int SUBCOLUMNAS_POR_GRUPO = 4;
    private const double ANCHO_COLUMNA_FIJA = 20;
    private const double ANCHO_SUBCOLUMNA_METRICA = 14;
    private const double ANCHO_TOTAL = 16;

    private static readonly XLColor ColorAzulCabeceraFija = XLColor.FromHtml("#00338D");
    private static readonly XLColor ColorBlanco = XLColor.White;
    private static readonly XLColor ColorGrisFilaAlterna = XLColor.FromHtml("#F2F2F2");

    private static readonly string[] ColoresCabeceraGrupoHex =
    {
        "#00B0B9",
        "#F4A261",
        "#7B68EE",
        "#A8A8A8",
        "#2E8B57",
        "#CD853F"
    };

    /// <summary>Número mínimo de columnas de ancho para fusionar cabecera corporativa.</summary>
    public const int NumeroColumnasAnchoCabeceraMinimo = 7;

    /// <summary>
    /// Calcula columnas del cuerpo para alinear la cabecera corporativa del <see cref="ExcelReporteBuilder"/>.
    /// </summary>
    public static int CalcularNumeroColumnasAnchoCabecera(int cantidadGruposCatalogo) =>
        Math.Max(
            NumeroColumnasAnchoCabeceraMinimo,
            CANTIDAD_COLUMNAS_FIJAS + (cantidadGruposCatalogo * SUBCOLUMNAS_POR_GRUPO) + 2);

    /// <summary>
    /// Escribe dos filas de encabezados y el cuerpo numérico.
    /// </summary>
    /// <returns>Última fila 1-based escrita.</returns>
    public static int EscribirTabla(
        IXLWorksheet hoja,
        int filaInicio,
        int columnaInicio,
        IReadOnlyList<ColumnaGrupoCatalogoInternacional> columnasGrupo,
        IReadOnlyList<FilaExportacionDetalleIncentivosInternacional> filas)
    {
        var filaActual = EscribirEncabezados(hoja, filaInicio, columnaInicio, columnasGrupo);
        return EscribirFilasDatos(hoja, filaActual, columnaInicio, columnasGrupo, filas);
    }

    private static int EscribirEncabezados(
        IXLWorksheet ws,
        int fila,
        int columnaInicio,
        IReadOnlyList<ColumnaGrupoCatalogoInternacional> columnasGrupo)
    {
        var filaGrupo = fila;
        var filaSub = fila + 1;
        var col = columnaInicio;

        var etiquetasFijas = new[]
        {
            ETIQUETA_IDENTIFICACION,
            ETIQUETA_NOMBRE,
            ETIQUETA_CARGO,
            ETIQUETA_CODIGO_AGENTE,
            ETIQUETA_UBICACION
        };

        foreach (var etiqueta in etiquetasFijas)
        {
            var rango = ws.Range(filaGrupo, col, filaSub, col);
            rango.Merge();
            var c = ws.Cell(filaGrupo, col);
            c.Value = etiqueta;
            AplicarEstiloCabeceraFija(c);
            col++;
        }

        for (var i = 0; i < columnasGrupo.Count; i++)
        {
            var colorGrupo = XLColor.FromHtml(ColoresCabeceraGrupoHex[i % ColoresCabeceraGrupoHex.Length]);
            var baseCol = col;
            var rangoTitulo = ws.Range(filaGrupo, baseCol, filaGrupo, baseCol + SUBCOLUMNAS_POR_GRUPO - 1);
            rangoTitulo.Merge();
            var celdaTitulo = ws.Cell(filaGrupo, baseCol);
            celdaTitulo.Value = columnasGrupo[i].TituloGrupo.ToUpperInvariant();
            AplicarEstiloCabeceraGrupoDinamico(celdaTitulo, colorGrupo);

            var subEtiquetas = new[]
            {
                ETIQUETA_PLANES_PAGADOS,
                ETIQUETA_PLANES_REFACT_ANULADOS,
                ETIQUETA_TOTAL_PUNTOS,
                ETIQUETA_TOTAL_PUNTOS_DIGITALIZADOS
            };
            for (var s = 0; s < SUBCOLUMNAS_POR_GRUPO; s++)
            {
                var cSub = ws.Cell(filaSub, baseCol + s);
                cSub.Value = subEtiquetas[s];
                AplicarEstiloSubcabeceraGrupo(cSub, colorGrupo);
            }

            col += SUBCOLUMNAS_POR_GRUPO;
        }

        var rangoTotalPuntos = ws.Range(filaGrupo, col, filaSub, col);
        rangoTotalPuntos.Merge();
        var cTot = ws.Cell(filaGrupo, col);
        cTot.Value = ETIQUETA_TOTAL_PUNTOS_GANADOS;
        AplicarEstiloCabeceraFija(cTot);
        col++;

        var rangoTotalDig = ws.Range(filaGrupo, col, filaSub, col);
        rangoTotalDig.Merge();
        var cTotDig = ws.Cell(filaGrupo, col);
        cTotDig.Value = ETIQUETA_TOTAL_PUNTOS_GANADOS_DIGITAL;
        AplicarEstiloCabeceraFija(cTotDig);

        ws.Row(filaGrupo).Height = 22;
        ws.Row(filaSub).Height = 36;
        ws.Row(filaSub).Style.Alignment.WrapText = true;

        return filaSub + 1;
    }

    private static int EscribirFilasDatos(
        IXLWorksheet ws,
        int fila,
        int columnaInicio,
        IReadOnlyList<ColumnaGrupoCatalogoInternacional> columnasGrupo,
        IReadOnlyList<FilaExportacionDetalleIncentivosInternacional> filas)
    {
        var indice = 0;
        foreach (var fp in filas)
        {
            var fondo = indice % 2 == 1 ? ColorGrisFilaAlterna : ColorBlanco;
            var col = columnaInicio;
            EscribirCeldaTexto(ws, fila, col++, fp.Identificacion, fondo);
            EscribirCeldaTexto(ws, fila, col++, fp.Nombre, fondo);
            EscribirCeldaTexto(ws, fila, col++, fp.Cargo, fondo);
            EscribirCeldaTexto(ws, fila, col++, fp.CodigoAgente, fondo);
            EscribirCeldaTexto(ws, fila, col++, fp.Ubicacion, fondo);

            for (var g = 0; g < columnasGrupo.Count; g++)
            {
                var m = g < fp.MetricasPorGrupoOrdenadas.Count
                    ? fp.MetricasPorGrupoOrdenadas[g]
                    : default;
                EscribirCeldaEntero(ws, fila, col++, m.PlanesPagados, fondo);
                EscribirCeldaEntero(ws, fila, col++, m.PlanesRefacturacionOAnulados, fondo);
                EscribirCeldaEntero(ws, fila, col++, m.TotalPuntos, fondo);
                EscribirCeldaEntero(ws, fila, col++, m.TotalPuntosDigitalizados, fondo);
            }

            EscribirCeldaEntero(ws, fila, col++, fp.TotalPuntosGanados, fondo, negrita: true);
            EscribirCeldaEntero(ws, fila, col, fp.TotalPuntosDigitalizados, fondo, negrita: true);
            fila++;
            indice++;
        }

        AjustarAnchos(ws, columnaInicio, columnasGrupo.Count);
        return fila - 1;
    }

    private static void AjustarAnchos(IXLWorksheet ws, int columnaInicio, int cantidadGrupos)
    {
        var ultima = columnaInicio + CANTIDAD_COLUMNAS_FIJAS + (cantidadGrupos * SUBCOLUMNAS_POR_GRUPO) + 2 - 1;
        for (var col = columnaInicio; col <= ultima; col++)
        {
            if (col < columnaInicio + CANTIDAD_COLUMNAS_FIJAS)
                ws.Column(col).Width = ANCHO_COLUMNA_FIJA;
            else if (col <= ultima - 2)
                ws.Column(col).Width = ANCHO_SUBCOLUMNA_METRICA;
            else
                ws.Column(col).Width = ANCHO_TOTAL;
        }
    }

    private static void AplicarEstiloCabeceraFija(IXLCell c)
    {
        c.Style.Font.Bold = true;
        c.Style.Fill.BackgroundColor = ColorAzulCabeceraFija;
        c.Style.Font.FontColor = ColorBlanco;
        c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        c.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        c.Style.Alignment.WrapText = true;
    }

    private static void AplicarEstiloCabeceraGrupoDinamico(IXLCell c, XLColor fondo)
    {
        c.Style.Font.Bold = true;
        c.Style.Fill.BackgroundColor = fondo;
        c.Style.Font.FontColor = ColorBlanco;
        c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        c.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        c.Style.Alignment.WrapText = true;
    }

    private static void AplicarEstiloSubcabeceraGrupo(IXLCell c, XLColor fondo)
    {
        c.Style.Font.Bold = true;
        c.Style.Fill.BackgroundColor = fondo;
        c.Style.Font.FontColor = ColorBlanco;
        c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        c.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        c.Style.Alignment.WrapText = true;
        c.Style.Font.FontSize = 9;
    }

    private static void EscribirCeldaTexto(IXLWorksheet ws, int fila, int col, string? texto, XLColor fondo)
    {
        var c = ws.Cell(fila, col);
        c.Value = texto ?? string.Empty;
        c.Style.Fill.BackgroundColor = fondo;
        c.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        c.Style.Alignment.WrapText = true;
    }

    private static void EscribirCeldaEntero(IXLWorksheet ws, int fila, int col, int valor, XLColor fondo, bool negrita = false)
    {
        var c = ws.Cell(fila, col);
        c.Value = valor;
        c.Style.NumberFormat.Format = FORMATO_ENTERO;
        c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        c.Style.Fill.BackgroundColor = fondo;
        if (negrita)
            c.Style.Font.Bold = true;
    }
}
