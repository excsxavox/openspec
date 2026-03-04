using System.Reflection;
using ClosedXML.Excel;
using Reportes.Aplicacion.DTOs;
using SaludSa.Compartido.Utilities;

namespace Reportes.Infraestructura.Exportacion.Excel;

/// <summary>
/// Construye un libro Excel con tres hojas: Liquidación Resumen, Liquidación Mensual Producto y Liquidación Distribución Primas.
/// Cada hoja tiene un título y una tabla con columnas según ExcelColumnAttribute del DTO.
/// </summary>
internal static class ReporteLiquidacionCompletoExcelBuilder
{
    private const int FilaTitulo = 1;
    private const int FilaEncabezados = 2;
    private const string FuenteCalibri = "Calibri";
    private const string FormatoDecimal = "#,##0.00";
    private const string FormatoFecha = "dd/MM/yyyy";
    private static readonly XLColor ColorAzulOscuro = XLColor.FromHtml("#0073cf");
    private static readonly XLColor ColorBlanco = XLColor.White;

    /// <summary>
    /// Genera el libro Excel con las tres hojas y los datos proporcionados.
    /// </summary>
    public static byte[] Build(
        List<ReporteLiquidacionResumenItemDto> datosResumen,
        List<ReporteLiquidacionMensualProductoItemDto> datosMensualProducto,
        List<ReporteLiquidacionDistribucionPrimasItemDto> datosDistribucionPrimas,
        string tituloGeneral = "Reporte de Liquidación")
    {
        using var workbook = new XLWorkbook();

        AgregarHojaResumen(workbook, datosResumen);
        AgregarHojaMensualProducto(workbook, datosMensualProducto);
        AgregarHojaDistribucionPrimas(workbook, datosDistribucionPrimas);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void AgregarHojaResumen(XLWorkbook workbook, List<ReporteLiquidacionResumenItemDto> datos)
    {
        const string nombreHoja = "Liquidación Resumen";
        var ws = workbook.Worksheets.Add(nombreHoja);
        AgregarTitulo(ws, "Reporte de Liquidación Resumen");
        AgregarTabla(ws, datos, FilaEncabezados, OrdenarPropiedadesExcel<ReporteLiquidacionResumenItemDto>());
    }

    private static void AgregarHojaMensualProducto(XLWorkbook workbook, List<ReporteLiquidacionMensualProductoItemDto> datos)
    {
        const string nombreHoja = "Liquidación Mensual Producto";
        var ws = workbook.Worksheets.Add(nombreHoja);
        AgregarTitulo(ws, "Reporte de Liquidación Mensual por Producto");
        AgregarTabla(ws, datos, FilaEncabezados, OrdenarPropiedadesExcel<ReporteLiquidacionMensualProductoItemDto>());
    }

    private static void AgregarHojaDistribucionPrimas(XLWorkbook workbook, List<ReporteLiquidacionDistribucionPrimasItemDto> datos)
    {
        const string nombreHoja = "Liquidación Distribución Primas";
        var ws = workbook.Worksheets.Add(nombreHoja);
        AgregarTitulo(ws, "Reporte de Liquidación Distribución de Primas");
        AgregarTabla(ws, datos, FilaEncabezados, OrdenarPropiedadesExcel<ReporteLiquidacionDistribucionPrimasItemDto>());
    }

    private static void AgregarTitulo(IXLWorksheet ws, string titulo)
    {
        var cell = ws.Cell(FilaTitulo, 1);
        cell.Value = titulo;
        cell.Style.Font.FontSize = 14;
        cell.Style.Font.Bold = true;
        ws.Row(FilaTitulo).Height = 22;
    }

    private static List<PropertyInfo> OrdenarPropiedadesExcel<T>()
    {
        var propiedades = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        return propiedades
            .Select(p => new { Propiedad = p, Atributo = p.GetCustomAttribute<ExcelColumnAttribute>() })
            .Where(x => x.Atributo == null || !x.Atributo.Hidden)
            .OrderBy(x => x.Atributo?.Order ?? int.MaxValue)
            .Select(x => x.Propiedad)
            .ToList();
    }

    private static void AgregarTabla<T>(IXLWorksheet ws, List<T> datos, int filaInicio, List<PropertyInfo> propiedades)
    {
        if (propiedades.Count == 0)
            return;

        var col = 1;
        foreach (var prop in propiedades)
        {
            var nombre = prop.GetCustomAttribute<ExcelColumnAttribute>()?.Name;
            if (string.IsNullOrWhiteSpace(nombre))
                nombre = prop.Name;
            var headerCell = ws.Cell(filaInicio, col);
            headerCell.Value = nombre;
            headerCell.Style.Font.Bold = true;
            headerCell.Style.Font.FontColor = ColorBlanco;
            headerCell.Style.Fill.BackgroundColor = ColorAzulOscuro;
            col++;
        }
        ws.Row(filaInicio).Height = 20;
        var filaDatos = filaInicio + 1;

        foreach (var item in datos)
        {
            col = 1;
            foreach (var prop in propiedades)
            {
                var valor = prop.GetValue(item);
                var cell = ws.Cell(filaDatos, col);
                AplicarFormatoCelda(cell, valor);
                col++;
            }
            filaDatos++;
        }

        if (datos.Count > 0)
        {
            var rango = ws.Range(filaInicio, 1, filaDatos - 1, propiedades.Count);
            rango.SetAutoFilter();
        }
        ws.Columns().AdjustToContents();
    }

    private static void AplicarFormatoCelda(IXLCell cell, object? valor)
    {
        if (valor is decimal decimalVal)
        {
            cell.Value = decimalVal;
            cell.Style.NumberFormat.Format = FormatoDecimal;
            return;
        }
        var decimalNulo = valor as decimal?;
        if (decimalNulo.HasValue)
        {
            cell.Value = decimalNulo.Value;
            cell.Style.NumberFormat.Format = FormatoDecimal;
            return;
        }
        if (valor is DateTime dt)
        {
            cell.Value = dt;
            cell.Style.DateFormat.Format = FormatoFecha;
            return;
        }
        var fechaNula = valor as DateTime?;
        if (fechaNula.HasValue)
        {
            cell.Value = fechaNula.Value;
            cell.Style.DateFormat.Format = FormatoFecha;
            return;
        }
        cell.Value = valor?.ToString() ?? string.Empty;
    }
}
