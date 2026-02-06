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

        // Determinar si las ventas son del tipo COMPLETADO para usar columnas diferentes
        var esVentasCompletadas = ventasList.Count > 0 && 
            ventasList.All(v => string.Equals(v.IdCatEstado, "COMPLETADO", StringComparison.OrdinalIgnoreCase));

        string[] encabezados;
        if (esVentasCompletadas)
        {
            // Columnas para ventas completadas: Sucursal, Producto, Plan, Fecha, ID Vendedor, Nombre Vendedor, ID Asegurado, Nombre Asegurado
            encabezados = new[]
            {
                "Sucursal",
                "Producto",
                "Plan",
                "Fecha",
                "ID Vendedor",
                "Nombre Vendedor",
                "ID Asegurado",
                "Nombre Asegurado"
            };
        }
        else
        {
            // Columnas estándar: Grupo de producto, Producto, Plan, Fecha, Sucursal, ID Vendedor, Nombre Vendedor, ID Cliente, Nombre Cliente
            encabezados = new[]
            {
                "Grupo de producto",
                "Producto",
                "Plan",
                "Fecha",
                "Sucursal",
                "ID Vendedor",
                "Nombre Vendedor",
                "ID Cliente",
                "Nombre Cliente"
            };
        }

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
            if (esVentasCompletadas)
            {
                // Formato para ventas completadas
                // Sucursal - usar Sucursal o NombreLugar como fallback
                var sucursal = !string.IsNullOrWhiteSpace(venta.Sucursal) 
                    ? venta.Sucursal 
                    : venta.NombreLugar ?? string.Empty;
                worksheet.Cell(fila, 1).Value = sucursal;
                // Producto
                worksheet.Cell(fila, 2).Value = venta.NombreProducto ?? string.Empty;
                // Plan
                worksheet.Cell(fila, 3).Value = venta.NombrePlan ?? string.Empty;
                // Fecha - usar FechaCreacion ya que FechaVenta puede estar null
                var fechaCell = worksheet.Cell(fila, 4);
                fechaCell.Value = venta.FechaCreacion;
                fechaCell.Style.DateFormat.Format = "dd/MM/yyyy";
                // ID Vendedor (número de identificación)
                worksheet.Cell(fila, 5).Value = venta.Vendedor?.NumeroIdentificacion ?? string.Empty;
                // Nombre Vendedor
                worksheet.Cell(fila, 6).Value = venta.NombreVendedor ?? string.Empty;
                // ID Asegurado (número de identificación del cliente)
                worksheet.Cell(fila, 7).Value = venta.Cliente?.NumeroIdentificacion ?? string.Empty;
                // Nombre Asegurado (nombre del cliente)
                worksheet.Cell(fila, 8).Value = venta.NombreCliente ?? string.Empty;
            }
            else
            {
                // Formato estándar
                // Grupo de producto
                worksheet.Cell(fila, 1).Value = venta.NombreGrupoProducto ?? string.Empty;
                // Producto
                worksheet.Cell(fila, 2).Value = venta.NombreProducto ?? string.Empty;
                // Plan
                worksheet.Cell(fila, 3).Value = venta.NombrePlan ?? string.Empty;
                // Fecha - usar FechaCreacion ya que FechaVenta puede estar null
                var fechaCell = worksheet.Cell(fila, 4);
                fechaCell.Value = venta.FechaCreacion;
                fechaCell.Style.DateFormat.Format = "dd/MM/yyyy";
                // Sucursal
                worksheet.Cell(fila, 5).Value = venta.Sucursal ?? string.Empty;
                // ID Vendedor (número de identificación)
                worksheet.Cell(fila, 6).Value = venta.Vendedor?.NumeroIdentificacion ?? string.Empty;
                // Nombre Vendedor
                worksheet.Cell(fila, 7).Value = venta.NombreVendedor ?? string.Empty;
                // ID Cliente (número de identificación)
                worksheet.Cell(fila, 8).Value = venta.Cliente?.NumeroIdentificacion ?? string.Empty;
                // Nombre Cliente
                worksheet.Cell(fila, 9).Value = venta.NombreCliente ?? string.Empty;
            }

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
