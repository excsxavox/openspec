using System.Globalization;
using System.Text;
using Grpc.Core;
using Microsoft.Extensions.Configuration;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Infraestructura.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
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

    private const string TITULO_HISTORIAL_PAGOS_Y_PROXIMO_PAGO = "Historial de pagos y próximo pago";

    /// <summary>Color corporativo del título (PDF ficha cliente / pagos).</summary>
    private const string ColorTituloPdfPagos = "#00338D";

    /// <summary>Misma clave que ExportarVentasExcelServicio (logo Nexsa vía Blob / Digitalización).</summary>
    private const string CLAVE_CONFIGURACION_LOGO_NEXA = "Exportacion:LogoUrlIzquierdo";

    private const string SUFIJO_HOST_BLOB = ".blob.core.windows.net";

    private readonly IConsultarPagosInstalmentosCasoDeUso _consultarPagosInstalmentos;
    private readonly IServicioPdf _servicioPdf;
    private readonly IConfiguration _configuration;
    private readonly IBlobStorageGrpcClient _blobStorageGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el caso de uso
    /// </summary>
    /// <param name="consultarPagosInstalmentos">Caso de uso que consulta pagos e instalmentos por IdContratoAffinity</param>
    /// <param name="servicioPdf">Servicio para convertir HTML a PDF</param>
    /// <param name="configuration">Configuración (logo Nexsa en <c>Exportacion:LogoUrlIzquierdo</c>).</param>
    /// <param name="blobStorageGrpcClient">Cliente gRPC Blob (Digitalización) para descargar la imagen.</param>
    /// <param name="loggerEventGrid">Logger ante fallos al cargar el logo.</param>
    public ExportarPagosFichaClientePdfCasoDeUso(
        IConsultarPagosInstalmentosCasoDeUso consultarPagosInstalmentos,
        IServicioPdf servicioPdf,
        IConfiguration configuration,
        IBlobStorageGrpcClient blobStorageGrpcClient,
        ILoggerPort loggerEventGrid)
    {
        _consultarPagosInstalmentos = consultarPagosInstalmentos ?? throw new ArgumentNullException(nameof(consultarPagosInstalmentos));
        _servicioPdf = servicioPdf ?? throw new ArgumentNullException(nameof(servicioPdf));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _blobStorageGrpcClient = blobStorageGrpcClient ?? throw new ArgumentNullException(nameof(blobStorageGrpcClient));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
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

        var logoDataUri = await ObtenerLogoNexaComoDataUriOExcepcionAsync(cancellationToken);
        var html = ConstruirHtmlPagos(respuesta.Pagos, logoDataUri);
        var pdfBytes = await _servicioPdf.ConvertirHtmlAPdfAsync(
            new List<string> { html },
            null,
            cancellationToken);

        var nombreArchivo = $"{NombreArchivoPrefijo}{idContratoAffinity}{ExtensionPdf}";
        return new ExportarPagosFichaClientePdfResultado(pdfBytes, nombreArchivo);
    }

    /// <summary>
    /// Obtiene el logo Nexsa en data URI con el mismo criterio que reportes:
    /// URL en configuración y bytes vía gRPC Blob (digitalización-api). Sin logo no se genera el PDF.
    /// </summary>
    private async Task<string> ObtenerLogoNexaComoDataUriOExcepcionAsync(CancellationToken cancellationToken)
    {
        var urlLogo = _configuration[CLAVE_CONFIGURACION_LOGO_NEXA];
        if (string.IsNullOrWhiteSpace(urlLogo))
        {
            throw new ErrorOperacionException(
                $"Falta la configuración {CLAVE_CONFIGURACION_LOGO_NEXA} para el logo del PDF (misma clave que exportación Excel de ventas).");
        }

        var (contenedor, nombreBlob) = ExtraerContenedorYNombreBlob(urlLogo, _loggerEventGrid);
        if (string.IsNullOrWhiteSpace(contenedor) || string.IsNullOrWhiteSpace(nombreBlob))
        {
            throw new ErrorOperacionException(
                $"La URL del logo no es un blob de Azure válido: {CLAVE_CONFIGURACION_LOGO_NEXA}.");
        }

        try
        {
            var bytes = await _blobStorageGrpcClient.ObtenerBlobAsync(
                contenedor,
                nombreBlob,
                nombreConexion: null,
                cancellationToken);

            if (bytes == null || bytes.Length == 0)
            {
                throw new ErrorOperacionException(
                    $"El servicio de almacenamiento devolvió vacío para el logo (contenedor: {contenedor}, blob: {nombreBlob}).");
            }

            var mime = ObtenerMimeTypePorExtension(nombreBlob);
            var base64 = Convert.ToBase64String(bytes);
            return $"data:{mime};base64,{base64}";
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                $"Error gRPC al obtener logo Nexsa (Blob/Digitalización). Contenedor: {contenedor}, Blob: {nombreBlob}, Status: {ex.StatusCode}",
                ex);
            throw new ErrorOperacionException(
                "No se pudo obtener el logo para el PDF mediante el servicio de almacenamiento (gRPC). Verifique gRPC:BlobStorageUrl y acceso al blob.",
                ex);
        }
        catch (Exception ex) when (ex is not ErrorOperacionException)
        {
            _loggerEventGrid.Error("Error al obtener logo Nexsa para PDF ficha cliente", ex);
            throw new ErrorOperacionException("No se pudo obtener el logo para el PDF.", ex);
        }
    }

    /// <summary>
    /// Igual que <c>ObtenerDatosSponsorParaReporteServicio</c> en reportes-api: segmentos de URL de Azure Blob.
    /// </summary>
    /// <param name="url">URL configurada del blob.</param>
    /// <param name="logger">Logger ante fallo al interpretar la URL (p. ej. escape inválido en <c>Uri.UnescapeDataString</c>).</param>
    private static (string? Contenedor, string? NombreBlob) ExtraerContenedorYNombreBlob(string url, ILoggerPort logger)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return (null, null);
        }

        try
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            {
                return (null, null);
            }

            if (!uri.Host.Contains(SUFIJO_HOST_BLOB, StringComparison.OrdinalIgnoreCase))
            {
                return (null, null);
            }

            var segments = uri.Segments;
            if (segments.Length < 3)
            {
                return (null, null);
            }

            var containerName = segments[1].TrimEnd('/');
            var blobName = string.Join("", segments.Skip(2)).TrimStart('/');
            blobName = Uri.UnescapeDataString(blobName);
            return (containerName, blobName);
        }
        catch (UriFormatException ex)
        {
            logger.Error(
                "No se pudo interpretar la URL del logo para extraer contenedor y nombre de blob (formato de URI o porcentajes inválidos).",
                ex);
            return (null, null);
        }
    }

    private static string ObtenerMimeTypePorExtension(string nombreBlob)
    {
        var ext = Path.GetExtension(nombreBlob).ToLowerInvariant();
        return ext switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".svg" => "image/svg+xml",
            _ => "image/png"
        };
    }

    /// <summary>
    /// Fragmento HTML sin documento anidado: el servicio PDF envuelve la plantilla en <c>.pdf-page</c>;
    /// un documento HTML completo aquí rompe el render (p. ej. imágenes no visibles en Chromium).
    /// </summary>
    private static string ConstruirHtmlPagos(PagosInstalmentosDto pagos, string logoDataUri)
    {
        var sb = new StringBuilder();
        sb.Append("<style>");
        sb.Append(".pagos-ficha-pdf{font-family:Segoe UI,Arial,sans-serif;margin:0;padding:12px 20px 20px 20px;}");
        sb.Append(".pagos-ficha-pdf .cabecera-logo{margin-bottom:16px;}");
        sb.Append(".pagos-ficha-pdf .cabecera-logo img{max-width:190px;height:auto;display:block;}");
        sb.Append(CultureInfo.InvariantCulture, $".pagos-ficha-pdf h1{{font-size:18px;color:{ColorTituloPdfPagos};margin:8px 0 0 0;text-align:center;width:100%;}}");
        sb.Append(".pagos-ficha-pdf table{border-collapse:collapse;width:100%;margin-top:16px;}");
        sb.Append(".pagos-ficha-pdf th,.pagos-ficha-pdf td{border:1px solid #ddd;padding:8px;text-align:left;}");
        sb.Append(".pagos-ficha-pdf th{background:#f5f5f5;}");
        sb.Append(".pagos-ficha-pdf .tabla-totales{margin-top:24px;max-width:400px;}");
        sb.Append(".pagos-ficha-pdf .tabla-totales th{background:#1e3a5f;color:#fff;}");
        sb.Append("</style>");
        sb.Append("<div class=\"pagos-ficha-pdf\">");
        sb.Append("<div class=\"cabecera-logo\"><img src=\"");
        sb.Append(logoDataUri);
        sb.Append("\" alt=\"Nexa\"/></div>");
        sb.Append("<h1>");
        sb.Append(EscaparHtml(TITULO_HISTORIAL_PAGOS_Y_PROXIMO_PAGO));
        sb.Append("</h1>");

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
        sb.Append("</tbody></table>");
        sb.Append("</div>");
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
