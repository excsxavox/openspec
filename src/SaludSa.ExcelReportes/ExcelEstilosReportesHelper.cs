using ClosedXML.Excel;
using SaludSa.Compartido.Utilities;

namespace SaludSa.ExcelReportes;

/// <summary>
/// Helper compartido para estilos de Excel de reportes (bordes, filtros aplicados).
/// Usado por Reportes y Ventas para mantener consistencia en la exportación.
/// </summary>
public static class ExcelEstilosReportesHelper
{
    /// <summary>Columna desde la que empieza el contenido (B).</summary>
    public const int ColumnaInicioContenido = 2;

    /// <summary>Azul oscuro institucional (#00338D): títulos, textos de cabecera y filas inferiores de encabezados de tabla.</summary>
    public const string HexColorAzulOscuroCorporativo = "#00338D";

    /// <summary>Turquesa de cabeceras de tabla Excel (#0073CF), alineado con resumen internacional y liquidación.</summary>
    public const string HexColorTurquesaCabeceraTabla = "#0073CF";

    /// <summary>Fondo Excel azul oscuro corporativo (<see cref="HexColorAzulOscuroCorporativo"/>).</summary>
    public static readonly XLColor ColorAzulOscuroCorporativo = XLColor.FromHtml(HexColorAzulOscuroCorporativo);

    /// <summary>Fondo Excel turquesa de cabecera de tabla (<see cref="HexColorTurquesaCabeceraTabla"/>).</summary>
    public static readonly XLColor ColorTurquesaCabeceraTabla = XLColor.FromHtml(HexColorTurquesaCabeceraTabla);

    private const string FuenteRoboto = "Roboto";

    /// <summary>
    /// Aplica un borde exterior alrededor del rango del header (título + filtros).
    /// </summary>
    /// <param name="worksheet">Hoja de trabajo.</param>
    /// <param name="filaInicio">Fila inicial del header (ej. 2).</param>
    /// <param name="filaFin">Fila final del header (última fila de filtros).</param>
    /// <param name="ultimaColumna">Última columna del header (debe coincidir con la tabla).</param>
    public static void AplicarBordeHeader(
        IXLWorksheet worksheet,
        int filaInicio,
        int filaFin,
        int ultimaColumna)
    {
        if (ultimaColumna < ColumnaInicioContenido || filaFin < filaInicio)
        {
            return;
        }

        var rangoHeader = worksheet.Range(filaInicio, ColumnaInicioContenido, filaFin, ultimaColumna);
        rangoHeader.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        rangoHeader.Style.Border.OutsideBorderColor = XLColor.Black;
    }

    /// <summary>
    /// Agrega la sección "Filtros aplicados" con el estilo estándar de reportes.
    /// </summary>
    /// <param name="worksheet">Hoja de trabajo.</param>
    /// <param name="filaInicio">Fila donde empieza la sección de filtros.</param>
    /// <param name="filtros">Diccionario de filtros (clave: nombre del filtro, valor: valor aplicado).</param>
    /// <param name="ultimaColumna">Última columna para merge (coincide con la tabla).</param>
    /// <returns>Última fila utilizada por los filtros.</returns>
    public static int AgregarFiltrosAplicados(
        IXLWorksheet worksheet,
        int filaInicio,
        IReadOnlyDictionary<string, string> filtros,
        int ultimaColumna)
    {
        int filaActual = filaInicio;

        foreach (var filtro in filtros.OrderBy(f => f.Key))
        {
            var nombreFiltro = FormatearNombreFiltro(filtro.Key);
            var labelCell = worksheet.Cell(filaActual, ColumnaInicioContenido);
            labelCell.Value = $"{nombreFiltro}:";
            labelCell.Style.Font.FontName = FuenteRoboto;
            labelCell.Style.Font.FontSize = 11;
            labelCell.Style.Font.Bold = true;
            labelCell.Style.Font.FontColor = ColorAzulOscuroCorporativo;
            labelCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

            var valorMostrar = string.IsNullOrWhiteSpace(filtro.Value) ? "Todos" : filtro.Value;
            var valueCell = worksheet.Cell(filaActual, ColumnaInicioContenido + 1);
            valueCell.Value = valorMostrar;
            valueCell.Style.Font.FontName = FuenteRoboto;
            valueCell.Style.Font.FontSize = 11;
            valueCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

            if (ultimaColumna > ColumnaInicioContenido + 1)
            {
                worksheet.Range(filaActual, ColumnaInicioContenido + 1, filaActual, ultimaColumna).Merge();
            }

            worksheet.Row(filaActual).Height = 20;
            filaActual++;
        }

        return filaActual - 1;
    }

    /// <summary>
    /// Formatea el nombre del filtro para mostrarlo de manera legible.
    /// </summary>
    private static string FormatearNombreFiltro(string nombre)
    {
        return string.IsNullOrWhiteSpace(nombre) ? nombre : FormatoTexto.ConvertirAFormatoEncabezado(nombre);
    }
}
