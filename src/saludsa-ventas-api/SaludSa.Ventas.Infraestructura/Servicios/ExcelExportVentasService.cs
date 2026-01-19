using ClosedXML.Excel;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;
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

            var headers = ObtenerEncabezados();
            ConfigurarEncabezados(worksheet, headers);
            EscribirDatosVentas(worksheet, ventas, headers);
            AjustarAnchoColumnas(worksheet);

            return ConvertirWorkbookABytes(workbook);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al generar el archivo Excel de ventas", ex);
            throw new InvalidOperationException("Error al generar el archivo Excel de ventas", ex);
        }
    }

    private static string[] ObtenerEncabezados()
    {
        return new[]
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
    }

    private static void ConfigurarEncabezados(IXLWorksheet worksheet, string[] headers)
    {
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

        worksheet.Row(1).Height = 25;
    }

    private static void EscribirDatosVentas(IXLWorksheet worksheet, List<VentaCompletaDto> ventas, string[] headers)
    {
        for (int i = 0; i < ventas.Count; i++)
        {
            var venta = ventas[i];
            var rowNumber = i + 2;
            EscribirDatosVenta(worksheet, venta, rowNumber, headers);
        }
    }

    private static void EscribirDatosVenta(IXLWorksheet worksheet, VentaCompletaDto venta, int rowNumber, string[] headers)
    {
        EscribirDatosBasicosVenta(worksheet, venta, rowNumber);
        EscribirDatosTitular(worksheet, venta, rowNumber);
        EscribirDatosCertificado(worksheet, venta, rowNumber);
        EscribirMetodosPago(worksheet, venta, rowNumber);
        EscribirCantidades(worksheet, venta, rowNumber);
        EscribirDatosAuditoria(worksheet, venta, rowNumber);
        AplicarBordesFila(worksheet, rowNumber, headers.Length);
    }

    private static void EscribirDatosBasicosVenta(IXLWorksheet worksheet, VentaCompletaDto venta, int rowNumber)
    {
        var v = venta.Venta;
        worksheet.Cell(rowNumber, 1).Value = v.IdVentas.ToString();
        worksheet.Cell(rowNumber, 2).Value = v.IdVentasPadre?.ToString() ?? string.Empty;
        worksheet.Cell(rowNumber, 3).Value = v.FechaCreacion;
        worksheet.Cell(rowNumber, 3).Style.DateFormat.Format = "dd/MM/yyyy HH:mm:ss";
        worksheet.Cell(rowNumber, 4).Value = v.IdCatEtapa ?? string.Empty;
        worksheet.Cell(rowNumber, 5).Value = v.IdCatEstado ?? string.Empty;
        worksheet.Cell(rowNumber, 6).Value = v.IdCatTipoVenta ?? string.Empty;
        worksheet.Cell(rowNumber, 7).Value = v.IdGrupoProducto;
        worksheet.Cell(rowNumber, 8).Value = v.IdProducto;
        worksheet.Cell(rowNumber, 9).Value = v.IdPlan;
        worksheet.Cell(rowNumber, 10).Value = v.Monto;
        worksheet.Cell(rowNumber, 10).Style.NumberFormat.Format = "#,##0.00";
        worksheet.Cell(rowNumber, 11).Value = v.IdCatFormaPago ?? string.Empty;
        worksheet.Cell(rowNumber, 12).Value = v.IdCatPeriodicidadPago ?? string.Empty;
        worksheet.Cell(rowNumber, 13).Value = v.IdVendedor.ToString();
    }

    private static void EscribirDatosTitular(IXLWorksheet worksheet, VentaCompletaDto venta, int rowNumber)
    {
        if (venta.Titular == null) return;

        var t = venta.Titular;
        worksheet.Cell(rowNumber, 14).Value = t.NumeroIdentificacion ?? string.Empty;
        worksheet.Cell(rowNumber, 15).Value = t.Nombres ?? string.Empty;
        worksheet.Cell(rowNumber, 16).Value = t.Apellidos ?? string.Empty;
        worksheet.Cell(rowNumber, 17).Value = t.CorreoElectronico ?? string.Empty;
        worksheet.Cell(rowNumber, 18).Value = t.Telefono ?? t.Celular ?? string.Empty;
    }

    private static void EscribirDatosCertificado(IXLWorksheet worksheet, VentaCompletaDto venta, int rowNumber)
    {
        var primerDocumento = venta.Documentos.FirstOrDefault();
        if (primerDocumento == null) return;

        worksheet.Cell(rowNumber, 19).Value = primerDocumento.NumeroCertificado ?? string.Empty;
        EscribirFechaGeneracionCertificado(worksheet, primerDocumento, rowNumber);
    }

    private static void EscribirFechaGeneracionCertificado(IXLWorksheet worksheet, DocumentoDto documento, int rowNumber)
    {
        if (!documento.FechaGeneracion.HasValue) return;

        var fechaCell = worksheet.Cell(rowNumber, 20);
        fechaCell.Value = documento.FechaGeneracion.Value;
        fechaCell.Style.DateFormat.Format = "dd/MM/yyyy HH:mm:ss";
    }

    private static void EscribirMetodosPago(IXLWorksheet worksheet, VentaCompletaDto venta, int rowNumber)
    {
        var metodosPago = FormatearMetodosPago(venta.MetodosPago);
        worksheet.Cell(rowNumber, 21).Value = string.Join("; ", metodosPago);
    }

    private static List<string> FormatearMetodosPago(List<MetodoPagoDto> metodosPago)
    {
        return metodosPago.Select(FormatearMetodoPago).ToList();
    }

    private static string FormatearMetodoPago(MetodoPagoDto metodoPago)
    {
        var info = metodoPago.IdCatTipoMetodoPago ?? string.Empty;
        var detalle = ObtenerDetalleMetodoPago(metodoPago);
        return string.IsNullOrEmpty(detalle) ? info : $"{info} - {detalle}";
    }

    private static string ObtenerDetalleMetodoPago(MetodoPagoDto metodoPago)
    {
        if (metodoPago.TarjetaCredito != null)
        {
            return $"Tarjeta: {metodoPago.TarjetaCredito.NumeroTarjeta}";
        }

        if (metodoPago.TransferenciaBancaria != null)
        {
            return $"Cuenta: {metodoPago.TransferenciaBancaria.NumeroCuenta}";
        }

        return string.Empty;
    }

    private static void EscribirCantidades(IXLWorksheet worksheet, VentaCompletaDto venta, int rowNumber)
    {
        worksheet.Cell(rowNumber, 22).Value = venta.Documentos.Count;
        worksheet.Cell(rowNumber, 23).Value = venta.Inmuebles.Count;
    }

    private static void EscribirDatosAuditoria(IXLWorksheet worksheet, VentaCompletaDto venta, int rowNumber)
    {
        worksheet.Cell(rowNumber, 24).Value = venta.Venta.UsuarioCreacion ?? string.Empty;
        EscribirFechaModificacion(worksheet, venta.Venta, rowNumber);
    }

    private static void EscribirFechaModificacion(IXLWorksheet worksheet, VentaDto venta, int rowNumber)
    {
        if (!venta.FechaModificacion.HasValue) return;

        var fechaCell = worksheet.Cell(rowNumber, 25);
        fechaCell.Value = venta.FechaModificacion.Value;
        fechaCell.Style.DateFormat.Format = "dd/MM/yyyy HH:mm:ss";
    }

    private static void AplicarBordesFila(IXLWorksheet worksheet, int rowNumber, int totalColumnas)
    {
        for (int col = 1; col <= totalColumnas; col++)
        {
            var cell = worksheet.Cell(rowNumber, col);
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.OutsideBorderColor = XLColor.Black;
        }
    }

    private static void AjustarAnchoColumnas(IXLWorksheet worksheet)
    {
        worksheet.Columns().AdjustToContents();
        foreach (var column in worksheet.ColumnsUsed())
        {
            column.Width += 2;
        }
    }

    private static byte[] ConvertirWorkbookABytes(XLWorkbook workbook)
    {
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }
}
