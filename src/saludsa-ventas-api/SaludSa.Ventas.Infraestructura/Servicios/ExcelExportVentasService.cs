using ClosedXML.Excel;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio para exportar ventas a Excel
/// </summary>
public class ExcelExportVentasService
{
    private readonly ILoggerPort _loggerEventGrid;

    public ExcelExportVentasService(ILoggerPort loggerEventGrid)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Genera un archivo Excel con la lista de ventas completas
    /// </summary>
    /// <param name="ventas">Lista de ventas completas a exportar</param>
    /// <returns>Array de bytes con el contenido del archivo Excel</returns>
    public byte[] ExportarVentas(List<VentaCompletaDto> ventas)
    {
        try
        {
            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Ventas");

            // Configurar encabezados
            var headers = new[]
            {
                "ID Venta",
                "ID Venta Padre",
                "Fecha Creación",
                "Etapa",
                "Estado",
                "Tipo Venta",
                "Grupo Producto",
                "Producto",
                "Plan",
                "Monto",
                "Forma Pago",
                "Periodicidad Pago",
                "Vendedor ID",
                "Titular - Identificación",
                "Titular - Nombres",
                "Titular - Apellidos",
                "Titular - Correo",
                "Titular - Teléfono",
                "Número Certificado",
                "Fecha Generación Certificado",
                "Métodos de Pago",
                "Cantidad Documentos",
                "Cantidad Inmuebles",
                "Usuario Creación",
                "Fecha Modificación"
            };

            // Escribir encabezados en la fila 1
            for (int i = 0; i < headers.Length; i++)
            {
                var cell = worksheet.Cell(1, i + 1);
                cell.Value = headers[i];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#4472C4");
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.OutsideBorderColor = XLColor.Black;
            }

            // Ajustar altura de la fila de encabezados
            worksheet.Row(1).Height = 25;

            // Escribir datos
            for (int i = 0; i < ventas.Count; i++)
            {
                var venta = ventas[i];
                var rowNumber = i + 2; // Empezar desde la fila 2

                // Datos básicos de la venta
                worksheet.Cell(rowNumber, 1).Value = venta.Venta.IdVentas.ToString();
                worksheet.Cell(rowNumber, 2).Value = venta.Venta.IdVentasPadre?.ToString() ?? string.Empty;
                worksheet.Cell(rowNumber, 3).Value = venta.Venta.FechaCreacion;
                worksheet.Cell(rowNumber, 3).Style.DateFormat.Format = "dd/MM/yyyy HH:mm:ss";
                worksheet.Cell(rowNumber, 4).Value = venta.Venta.IdCatEtapa ?? string.Empty;
                worksheet.Cell(rowNumber, 5).Value = venta.Venta.IdCatEstado ?? string.Empty;
                worksheet.Cell(rowNumber, 6).Value = venta.Venta.IdCatTipoVenta ?? string.Empty;
                worksheet.Cell(rowNumber, 7).Value = venta.Venta.IdGrupoProducto;
                worksheet.Cell(rowNumber, 8).Value = venta.Venta.IdProducto;
                worksheet.Cell(rowNumber, 9).Value = venta.Venta.IdPlan;
                worksheet.Cell(rowNumber, 10).Value = venta.Venta.Monto;
                worksheet.Cell(rowNumber, 10).Style.NumberFormat.Format = "#,##0.00";
                worksheet.Cell(rowNumber, 11).Value = venta.Venta.IdCatFormaPago ?? string.Empty;
                worksheet.Cell(rowNumber, 12).Value = venta.Venta.IdCatPeriodicidadPago ?? string.Empty;
                worksheet.Cell(rowNumber, 13).Value = venta.Venta.IdVendedor.ToString();

                // Datos del titular
                if (venta.Titular != null)
                {
                    worksheet.Cell(rowNumber, 14).Value = venta.Titular.NumeroIdentificacion ?? string.Empty;
                    worksheet.Cell(rowNumber, 15).Value = venta.Titular.Nombres ?? string.Empty;
                    worksheet.Cell(rowNumber, 16).Value = venta.Titular.Apellidos ?? string.Empty;
                    worksheet.Cell(rowNumber, 17).Value = venta.Titular.CorreoElectronico ?? string.Empty;
                    worksheet.Cell(rowNumber, 18).Value = venta.Titular.Telefono ?? venta.Titular.Celular ?? string.Empty;
                }

                // Datos del primer documento (certificado)
                var primerDocumento = venta.Documentos.FirstOrDefault();
                if (primerDocumento != null)
                {
                    worksheet.Cell(rowNumber, 19).Value = primerDocumento.NumeroCertificado ?? string.Empty;
                    if (primerDocumento.FechaGeneracion.HasValue)
                    {
                        worksheet.Cell(rowNumber, 20).Value = primerDocumento.FechaGeneracion.Value;
                        worksheet.Cell(rowNumber, 20).Style.DateFormat.Format = "dd/MM/yyyy HH:mm:ss";
                    }
                }

                // Métodos de pago (concatenados)
                var metodosPago = venta.MetodosPago
                    .Select(mp =>
                    {
                        var info = mp.IdCatTipoMetodoPago ?? string.Empty;
                        if (mp.TarjetaCredito != null)
                        {
                            info += $" - Tarjeta: {mp.TarjetaCredito.NumeroTarjeta}";
                        }
                        else if (mp.TransferenciaBancaria != null)
                        {
                            info += $" - Cuenta: {mp.TransferenciaBancaria.NumeroCuenta}";
                        }
                        return info;
                    })
                    .ToList();
                worksheet.Cell(rowNumber, 21).Value = string.Join("; ", metodosPago);

                // Cantidades
                worksheet.Cell(rowNumber, 22).Value = venta.Documentos.Count;
                worksheet.Cell(rowNumber, 23).Value = venta.Inmuebles.Count;

                // Auditoría
                worksheet.Cell(rowNumber, 24).Value = venta.Venta.UsuarioCreacion ?? string.Empty;
                if (venta.Venta.FechaModificacion.HasValue)
                {
                    worksheet.Cell(rowNumber, 25).Value = venta.Venta.FechaModificacion.Value;
                    worksheet.Cell(rowNumber, 25).Style.DateFormat.Format = "dd/MM/yyyy HH:mm:ss";
                }

                // Aplicar bordes a todas las celdas
                for (int col = 1; col <= headers.Length; col++)
                {
                    var cell = worksheet.Cell(rowNumber, col);
                    cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    cell.Style.Border.OutsideBorderColor = XLColor.Black;
                }
            }

            // Ajustar ancho de columnas automáticamente
            worksheet.Columns().AdjustToContents();

            // Agregar un poco de padding adicional a las columnas
            foreach (var column in worksheet.ColumnsUsed())
            {
                column.Width += 2;
            }

            // Convertir a array de bytes
            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al generar el archivo Excel de ventas", ex);
            throw new InvalidOperationException("Error al generar el archivo Excel de ventas", ex);
        }
    }
}
