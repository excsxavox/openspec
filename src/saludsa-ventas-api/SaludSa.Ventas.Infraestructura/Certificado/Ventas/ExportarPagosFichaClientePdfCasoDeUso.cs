using System.Globalization;
using System.Text;
using SaludSa.Compartido.Infraestructura.Servicios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Infraestructura.Certificado.Ventas;

/// <summary>
/// Caso de uso que obtiene los mismos datos que GET ficha-cliente/pagos y genera un PDF con esa información
/// </summary>
public class ExportarPagosFichaClientePdfCasoDeUso : IExportarPagosFichaClientePdfCasoDeUso
{
    private const string FormatoFecha = "dd-MM-yyyy";
    private const string NombreArchivoPrefijo = "pagos-ficha-cliente-";
    private const string ExtensionPdf = ".pdf";

    private readonly IConsultarPagosInstalmentosCasoDeUso _consultarPagosInstalmentos;
    private readonly IServicioPdf _servicioPdf;

    /// <summary>
    /// Inicializa el caso de uso
    /// </summary>
    /// <param name="consultarPagosInstalmentos">Caso de uso que consulta pagos e instalmentos por IdContratoAffinity</param>
    /// <param name="servicioPdf">Servicio para convertir HTML a PDF</param>
    public ExportarPagosFichaClientePdfCasoDeUso(
        IConsultarPagosInstalmentosCasoDeUso consultarPagosInstalmentos,
        IServicioPdf servicioPdf)
    {
        _consultarPagosInstalmentos = consultarPagosInstalmentos ?? throw new ArgumentNullException(nameof(consultarPagosInstalmentos));
        _servicioPdf = servicioPdf ?? throw new ArgumentNullException(nameof(servicioPdf));
    }

    /// <inheritdoc />
    public async Task<ExportarPagosFichaClientePdfResultado?> EjecutarAsync(
        long idContratoAffinity,
        CancellationToken cancellationToken = default)
    {
        var request = new ConsultarPagosInstalmentosRequest(idContratoAffinity);
        var respuesta = await _consultarPagosInstalmentos.EjecutarAsync(request, cancellationToken);

        if (respuesta.Pagos == null)
        {
            return null;
        }

        var html = ConstruirHtmlPagos(respuesta.Pagos);
        var pdfBytes = await _servicioPdf.ConvertirHtmlAPdfAsync(
            new List<string> { html },
            null,
            cancellationToken);

        var nombreArchivo = $"{NombreArchivoPrefijo}{idContratoAffinity}{ExtensionPdf}";
        return new ExportarPagosFichaClientePdfResultado(pdfBytes, nombreArchivo);
    }

    private static string ConstruirHtmlPagos(PagosInstalmentosDto pagos)
    {
        var sb = new StringBuilder();
        sb.Append("<!DOCTYPE html><html><head><meta charset=\"utf-8\"><style>");
        sb.Append("body{font-family:Segoe UI,Arial,sans-serif;margin:20px;}");
        sb.Append("h1{font-size:18px;color:#333;}");
        sb.Append("table{border-collapse:collapse;width:100%;margin-top:16px;}");
        sb.Append("th,td{border:1px solid #ddd;padding:8px;text-align:left;}");
        sb.Append("th{background:#f5f5f5;}");
        sb.Append(".tabla-totales{margin-top:24px;max-width:400px;}");
        sb.Append(".tabla-totales th{background:#1e3a5f;color:#fff;}");
        sb.Append("</style></head><body>");

        sb.Append("<h1>Historial de pagos y próximo pago</h1>");

        sb.Append("<table><thead><tr>");
        sb.Append("<th>N° CUOTA</th><th>FECHA A PAGAR</th><th>FECHA PAGADA</th><th>MONTO</th><th>ESTADO</th>");
        sb.Append("</tr></thead><tbody>");

        foreach (var i in pagos.Installments)
        {
            sb.Append("<tr>");
            sb.Append($"<td>{EscaparHtml(i.PaymentInstallmentNumber.ToString())}</td>");
            sb.Append($"<td>{FormatearFecha(i.DateToPay)}</td>");
            sb.Append($"<td>{FormatearFecha(i.DatePaid)}</td>");
            sb.Append($"<td>{FormatearMontoConSigno(i.InstallmentAmount)}</td>");
            sb.Append($"<td>{EscaparHtml(i.InstallmentStatusName)}</td>");
            sb.Append("</tr>");
        }

        sb.Append("</tbody></table>");

        sb.Append("<table class=\"tabla-totales\"><thead><tr><th>Concepto</th><th>Valor</th></tr></thead><tbody>");
        sb.Append($"<tr><td>FECHA ÚLTIMA NOTA DE CRÉDITO</td><td>N/A</td></tr>");
        sb.Append($"<tr><td>VALOR TOTAL NOTAS DE CRÉDITO</td><td>{FormatearMontoConSigno(pagos.TotalCreditNote)}</td></tr>");
        sb.Append($"<tr><td>TOTAL PAGADO</td><td>{FormatearMontoConSigno(pagos.TotalPaid)}</td></tr>");
        sb.Append($"<tr><td>TOTAL NOTAS DE CRÉDITO</td><td>-{FormatearMontoConSigno(pagos.TotalCreditNote)}</td></tr>");
        sb.Append($"<tr><td><strong>TOTAL FINAL</strong></td><td><strong>{FormatearMontoConSigno(pagos.Total)}</strong></td></tr>");
        sb.Append("</tbody></table></body></html>");
        return sb.ToString();
    }

    private static string FormatearMontoConSigno(decimal monto) =>
        "$" + monto.ToString("N2", CultureInfo.InvariantCulture);

    private static string FormatearFecha(DateTime? fecha) =>
        fecha.HasValue ? fecha.Value.ToString(FormatoFecha, CultureInfo.InvariantCulture) : "";

    private static string EscaparHtml(string? valor)
    {
        if (string.IsNullOrEmpty(valor)) return "";
        return valor
            .Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal)
            .Replace("\"", "&quot;", StringComparison.Ordinal);
    }
}
