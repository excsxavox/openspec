using ClosedXML.Excel;
using SaludSa.ExcelReportes;

namespace Reportes.Infraestructura.Exportacion.Excel;

/// <summary>
/// Escribe la tabla del reporte de resumen mensual de incentivos por ventas (cabecera en dos filas como el formato corporativo).
/// </summary>
internal static class ResumenIncentivosVentasMensualExcelBuilder
{
    /// <summary>Número de columnas de datos (ancho mínimo de cabecera corporativa).</summary>
    public const int NumeroColumnas = 9;

    private static readonly XLColor ColorFondoFilaDatos = XLColor.White;
    private const string FormatoMoneda = "$#,##0";

    /// <summary>
    /// Escribe encabezados en dos filas y el cuerpo. Fila 1–2: cabecera; desde fila 3: datos.
    /// </summary>
    /// <param name="hoja">Hoja de trabajo.</param>
    /// <param name="filaInicio">Fila 1-based de la primera fila de cabecera.</param>
    /// <param name="columnaInicio">Columna 1-based inicial.</param>
    /// <param name="filas">Filas de datos.</param>
    /// <param name="esInformeGerente">Si es true, la quinta columna es «Número de vendedores»; si es false, «Con o sin presupuesto».</param>
    /// <returns>Última fila 1-based ocupada por datos.</returns>
    public static int EscribirTabla(
        IXLWorksheet hoja,
        int filaInicio,
        int columnaInicio,
        IReadOnlyList<FilaResumenIncentivosVentasMensualExcel> filas,
        bool esInformeGerente)
    {
        var f1 = filaInicio;
        var f2 = filaInicio + 1;
        EscribirEncabezadosDosFilas(hoja, f1, columnaInicio, esInformeGerente);

        var filaDatos = f2 + 1;
        for (var i = 0; i < filas.Count; i++)
        {
            EscribirFilaDatos(hoja, filaDatos, columnaInicio, filas[i], ColorFondoFilaDatos, esInformeGerente);
            AplicarBordesFila(hoja, filaDatos, columnaInicio, NumeroColumnas);
            filaDatos++;
        }

        var ultimaFilaTabla = filaDatos - 1;
        if (filas.Count > 0)
        {
            hoja.Range(f1, columnaInicio, ultimaFilaTabla, columnaInicio + NumeroColumnas - 1).SetAutoFilter();
        }

        AjustarAnchosColumnas(hoja, columnaInicio);
        return ultimaFilaTabla;
    }

    private const string EncabezadoColumnaPresupuesto = "CON O SIN PRESUPUESTO";
    private const string EncabezadoColumnaNumeroVendedores = "NÚMERO DE VENDEDORES";

    private static void EscribirEncabezadosDosFilas(IXLWorksheet ws, int f1, int colInicio, bool esInformeGerente)
    {
        var f2 = f1 + 1;
        var tituloQuintaColumna = esInformeGerente ? EncabezadoColumnaNumeroVendedores : EncabezadoColumnaPresupuesto;
        var titulosFilaUnica = new[]
        {
            "IDENTIFICACIÓN",
            "NOMBRE",
            "CIUDAD",
            "DEPARTAMENTO",
            tituloQuintaColumna,
            string.Empty,
            string.Empty,
            "TOTAL VENTAS",
            "TOTAL COMISIÓN"
        };

        for (var i = 0; i < 5; i++)
        {
            var c = colInicio + i;
            var rango = ws.Range(f1, c, f1 + 1, c);
            rango.Merge();
            var celda = ws.Cell(f1, c);
            celda.Value = titulosFilaUnica[i];
            AplicarEstiloCabeceraTabla(celda);
        }

        var cSolo = colInicio + 5;
        var cFam = colInicio + 6;
        ws.Cell(f1, cSolo).Value = "SOLO TITULAR";
        ws.Cell(f1, cFam).Value = "TITULAR + FAMILIA";
        ws.Cell(f2, cSolo).Value = "VENTAS";
        ws.Cell(f2, cFam).Value = "VENTAS";
        AplicarEstiloCabeceraTabla(ws.Cell(f1, cSolo));
        AplicarEstiloCabeceraTabla(ws.Cell(f1, cFam));
        AplicarEstiloCabeceraTabla(ws.Cell(f2, cSolo));
        AplicarEstiloCabeceraTabla(ws.Cell(f2, cFam));

        for (var i = 7; i < 9; i++)
        {
            var c = colInicio + i;
            var rango = ws.Range(f1, c, f1 + 1, c);
            rango.Merge();
            var celda = ws.Cell(f1, c);
            celda.Value = titulosFilaUnica[i];
            AplicarEstiloCabeceraTabla(celda);
        }

        var bordeFino = XLBorderStyleValues.Thin;
        for (var col = 0; col < NumeroColumnas; col++)
        {
            var c = colInicio + col;
            ws.Range(f1, c, f2, c).Style.Border.OutsideBorder = bordeFino;
            ws.Range(f1, c, f2, c).Style.Border.OutsideBorderColor = XLColor.White;
        }
    }

    private static void AplicarEstiloCabeceraTabla(IXLCell celda)
    {
        AplicarEstiloCabeceraBase(celda, ExcelEstilosReportesHelper.ColorTurquesaCabeceraTabla);
    }

    private static void AplicarEstiloCabeceraBase(IXLCell celda, XLColor fondo)
    {
        celda.Style.Font.FontName = "Calibri";
        celda.Style.Font.FontSize = 11;
        celda.Style.Font.Bold = true;
        celda.Style.Font.FontColor = XLColor.White;
        celda.Style.Fill.BackgroundColor = fondo;
        celda.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        celda.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        celda.Style.Alignment.WrapText = true;
    }

    private static void AjustarAnchosColumnas(IXLWorksheet ws, int colInicio)
    {
        ws.Column(colInicio + 0).Width = 16;
        ws.Column(colInicio + 1).Width = 40;
        ws.Column(colInicio + 2).Width = 14;
        ws.Column(colInicio + 3).Width = 38;
        ws.Column(colInicio + 4).Width = 24;
        ws.Column(colInicio + 5).Width = 18;
        ws.Column(colInicio + 6).Width = 22;
        ws.Column(colInicio + 7).Width = 14;
        ws.Column(colInicio + 8).Width = 16;
    }

    private static void EscribirFilaDatos(
        IXLWorksheet worksheet,
        int fila,
        int colInicio,
        FilaResumenIncentivosVentasMensualExcel dto,
        XLColor fondoFila,
        bool esInformeGerente)
    {
        var c = colInicio;
        EscribirTexto(worksheet, fila, c++, dto.Identificacion ?? string.Empty, fondoFila, XLAlignmentHorizontalValues.Left);
        EscribirTexto(worksheet, fila, c++, dto.Nombre ?? string.Empty, fondoFila, XLAlignmentHorizontalValues.Left);
        EscribirTexto(worksheet, fila, c++, dto.Ciudad ?? string.Empty, fondoFila, XLAlignmentHorizontalValues.Center);
        EscribirTexto(worksheet, fila, c++, dto.Departamento ?? string.Empty, fondoFila, XLAlignmentHorizontalValues.Left);
        if (esInformeGerente)
            EscribirEntero(worksheet, fila, c++, dto.NumeroVendedores, fondoFila);
        else
            EscribirTexto(worksheet, fila, c++, dto.TextoPresupuesto, fondoFila, XLAlignmentHorizontalValues.Center);
        EscribirEntero(worksheet, fila, c++, dto.VentasTitularSolo, fondoFila);
        EscribirEntero(worksheet, fila, c++, dto.VentasTitularFamilia, fondoFila);
        EscribirEntero(worksheet, fila, c++, dto.TotalVentas, fondoFila);
        var celdaComision = worksheet.Cell(fila, c);
        celdaComision.Value = dto.TotalComision;
        celdaComision.Style.NumberFormat.Format = FormatoMoneda;
        celdaComision.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        celdaComision.Style.Fill.BackgroundColor = fondoFila;
        celdaComision.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
    }

    private static void EscribirTexto(
        IXLWorksheet worksheet,
        int fila,
        int col,
        string texto,
        XLColor fondo,
        XLAlignmentHorizontalValues horizontal)
    {
        var cell = worksheet.Cell(fila, col);
        cell.Value = texto;
        cell.Style.Fill.BackgroundColor = fondo;
        cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        cell.Style.Alignment.WrapText = true;
        cell.Style.Alignment.Horizontal = horizontal;
    }

    private static void EscribirEntero(IXLWorksheet worksheet, int fila, int col, int valor, XLColor fondo)
    {
        var cell = worksheet.Cell(fila, col);
        cell.Value = valor;
        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        cell.Style.Fill.BackgroundColor = fondo;
        cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
    }

    private static void AplicarBordesFila(IXLWorksheet worksheet, int fila, int colInicio, int cantidadColumnas)
    {
        for (var i = 0; i < cantidadColumnas; i++)
        {
            var celda = worksheet.Cell(fila, colInicio + i);
            celda.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            celda.Style.Border.OutsideBorderColor = XLColor.FromHtml("#4F81BD");
        }
    }
}

/// <summary>
/// Fila lista para escribir en Excel (valores ya normalizados).
/// </summary>
internal sealed record FilaResumenIncentivosVentasMensualExcel(
    string? Identificacion,
    string? Nombre,
    string? Ciudad,
    string? Departamento,
    string TextoPresupuesto,
    int NumeroVendedores,
    int VentasTitularSolo,
    int VentasTitularFamilia,
    int TotalVentas,
    decimal TotalComision);
