using ClosedXML.Excel;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio para exportar ventas a Excel usando ClosedXML
/// </summary>
public class ExportarVentasExcelServicio : IExportarVentasExcelServicio
{
    private const string NombreHoja = "Ventas";

    public Task<Stream> GenerarExcelAsync(
        IEnumerable<VentaConClienteDto> ventas,
        CancellationToken cancellationToken = default)
    {
        var ventasList = ventas.ToList();

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add(NombreHoja);

        // Configurar encabezados
        var encabezados = new[]
        {
            "ID Venta",
            "Fecha Venta",
            "Cliente",
            "Producto",
            "Grupo Producto",
            "Plan",
            "Vendedor",
            "Estado",
            "Zona",
            "Lugar"
        };

        // Escribir encabezados con formato
        for (int i = 0; i < encabezados.Length; i++)
        {
            var cell = worksheet.Cell(1, i + 1);
            cell.Value = encabezados[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.LightGray;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        // Escribir datos
        int fila = 2;
        foreach (var venta in ventasList)
        {
            worksheet.Cell(fila, 1).Value = venta.IdVentas.ToString();
            worksheet.Cell(fila, 2).Value = venta.FechaVenta?.ToString("yyyy-MM-dd") ?? string.Empty;
            worksheet.Cell(fila, 3).Value = venta.NombreCliente ?? string.Empty;
            worksheet.Cell(fila, 4).Value = venta.NombreProducto ?? string.Empty;
            worksheet.Cell(fila, 5).Value = venta.NombreGrupoProducto ?? string.Empty;
            worksheet.Cell(fila, 6).Value = venta.NombrePlan ?? string.Empty;
            worksheet.Cell(fila, 7).Value = venta.NombreVendedor ?? string.Empty;
            worksheet.Cell(fila, 8).Value = venta.IdCatEstado ?? string.Empty;
            worksheet.Cell(fila, 9).Value = venta.NombreJerarquiaZona ?? string.Empty;
            worksheet.Cell(fila, 10).Value = venta.NombreLugar ?? string.Empty;

            // Aplicar bordes a las celdas de datos
            for (int col = 1; col <= encabezados.Length; col++)
            {
                worksheet.Cell(fila, col).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            }

            fila++;
        }

        // Ajustar ancho de columnas automáticamente
        worksheet.Columns().AdjustToContents();

        // Crear stream en memoria y guardar el workbook
        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        return Task.FromResult<Stream>(stream);
    }
}
