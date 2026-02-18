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
                EscribirFilaVentaCompletada(worksheet, fila, venta);
            }
            else
            {
                EscribirFilaVentaEstandar(worksheet, fila, venta);
            }

            AplicarBordesFila(worksheet, fila, encabezados.Length);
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

    /// <summary>
    /// Escribe una fila de venta completada en el worksheet.
    /// La columna Fecha muestra la fecha de venta (FechaVenta), coherente con la tabla Ventas Realizadas.
    /// </summary>
    private static void EscribirFilaVentaCompletada(IXLWorksheet worksheet, int fila, VentaConClienteDto venta)
    {
        var sucursal = !string.IsNullOrWhiteSpace(venta.Sucursal) 
            ? venta.Sucursal 
            : venta.NombreLugar ?? string.Empty;
        
        worksheet.Cell(fila, 1).Value = sucursal;
        worksheet.Cell(fila, 2).Value = venta.NombreProducto ?? string.Empty;
        worksheet.Cell(fila, 3).Value = venta.NombrePlan ?? string.Empty;
        var fechaParaColumna = venta.FechaVenta ?? venta.FechaCreacion;
        EscribirFecha(worksheet, fila, 4, fechaParaColumna);
        worksheet.Cell(fila, 5).Value = venta.Vendedor?.NumeroIdentificacion ?? string.Empty;
        worksheet.Cell(fila, 6).Value = venta.NombreVendedor ?? string.Empty;
        worksheet.Cell(fila, 7).Value = venta.Cliente?.NumeroIdentificacion ?? string.Empty;
        worksheet.Cell(fila, 8).Value = venta.NombreCliente ?? string.Empty;
    }

    /// <summary>
    /// Escribe una fila de venta estándar en el worksheet.
    /// La columna Fecha muestra la fecha de venta (FechaVenta) cuando existe, coherente con la tabla Ventas.
    /// </summary>
    private static void EscribirFilaVentaEstandar(IXLWorksheet worksheet, int fila, VentaConClienteDto venta)
    {
        worksheet.Cell(fila, 1).Value = venta.NombreGrupoProducto ?? string.Empty;
        worksheet.Cell(fila, 2).Value = venta.NombreProducto ?? string.Empty;
        worksheet.Cell(fila, 3).Value = venta.NombrePlan ?? string.Empty;
        var fechaParaColumna = venta.FechaVenta ?? venta.FechaCreacion;
        EscribirFecha(worksheet, fila, 4, fechaParaColumna);
        worksheet.Cell(fila, 5).Value = venta.Sucursal ?? string.Empty;
        worksheet.Cell(fila, 6).Value = venta.Vendedor?.NumeroIdentificacion ?? string.Empty;
        worksheet.Cell(fila, 7).Value = venta.NombreVendedor ?? string.Empty;
        worksheet.Cell(fila, 8).Value = venta.Cliente?.NumeroIdentificacion ?? string.Empty;
        worksheet.Cell(fila, 9).Value = venta.NombreCliente ?? string.Empty;
    }

    /// <summary>
    /// Aplica bordes a todas las celdas de una fila
    /// </summary>
    private static void AplicarBordesFila(IXLWorksheet worksheet, int fila, int cantidadColumnas)
    {
        for (int col = 1; col <= cantidadColumnas; col++)
        {
            worksheet.Cell(fila, col).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }
    }

    /// <summary>
    /// Escribe la fecha en una celda de Excel con formato dd/MM/yyyy
    /// </summary>
    private static void EscribirFecha(IXLWorksheet worksheet, int fila, int columna, DateTime? fechaCreacion)
    {
        var fechaCell = worksheet.Cell(fila, columna);
        
        if (!fechaCreacion.HasValue || fechaCreacion.Value == DateTime.MinValue)
        {
            fechaCell.Value = string.Empty;
            return;
        }

        fechaCell.SetValue(fechaCreacion.Value);
        fechaCell.Style.DateFormat.Format = "dd/MM/yyyy";
    }
}
