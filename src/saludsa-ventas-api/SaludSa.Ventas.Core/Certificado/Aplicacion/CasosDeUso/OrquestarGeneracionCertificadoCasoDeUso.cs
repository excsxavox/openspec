using Microsoft.Extensions.Configuration;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que orquesta el ciclo completo de generación de certificados
/// </summary>
public class OrquestarGeneracionCertificadoCasoDeUso : IOrquestarGeneracionCertificadoCasoDeUso
{
    private const string ExtensionPdf = ".pdf";

    private readonly IGenerarCertificadoCasoDeUso _generarCertificadoCasoDeUso;
    private readonly IObtenerCertificadoExistenteCasoDeUso _obtenerCertificadoExistenteCasoDeUso;
    private readonly IProcesarSalidaPdfCasoDeUso _procesarSalidaPdfCasoDeUso;
    private readonly IEnriquecerCertificadoRequestDesdeVentaServicio _enriquecerRequestServicio;
    private readonly IConfiguration _configuration;

    public OrquestarGeneracionCertificadoCasoDeUso(
        IGenerarCertificadoCasoDeUso generarCertificadoCasoDeUso,
        IObtenerCertificadoExistenteCasoDeUso obtenerCertificadoExistenteCasoDeUso,
        IProcesarSalidaPdfCasoDeUso procesarSalidaPdfCasoDeUso,
        IEnriquecerCertificadoRequestDesdeVentaServicio enriquecerRequestServicio,
        IConfiguration configuration)
    {
        _generarCertificadoCasoDeUso = generarCertificadoCasoDeUso;
        _obtenerCertificadoExistenteCasoDeUso = obtenerCertificadoExistenteCasoDeUso;
        _procesarSalidaPdfCasoDeUso = procesarSalidaPdfCasoDeUso;
        _enriquecerRequestServicio = enriquecerRequestServicio ?? throw new ArgumentNullException(nameof(enriquecerRequestServicio));
        _configuration = configuration;
    }

    public async Task<OrquestarGeneracionCertificadoResponse> EjecutarAsync(
        GenerarCertificadoRequest request,
        long? idAffinityDelToken,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // 1. Enriquecer request: si idEmpresa es null, tomarlo del token (idAffinity)
            request = EnriquecerRequestDesdeToken(request, idAffinityDelToken);

            // 2. Intentar obtener certificado existente (solo si numeroCertificado está informado)
            byte[]? certificadoExistente = null;
            if (!string.IsNullOrWhiteSpace(request.NumeroCertificado))
            {
                certificadoExistente = await _obtenerCertificadoExistenteCasoDeUso.ObtenerAsync(
                    request.IdVentas,
                    request.NumeroCertificado,
                    cancellationToken);
            }

            if (certificadoExistente != null)
            {
                return RetornarCertificadoExistente(certificadoExistente, request);
            }

            // 3. Generar certificado HTML
            var resultado = await _generarCertificadoCasoDeUso.EjecutarAsync(request, cancellationToken);

            if (!resultado.EsExitoso)
            {
                return RetornarErrorGeneracion(resultado.Error);
            }

            var certificadoGenerado = resultado.Valor;
            if (certificadoGenerado == null)
            {
                return RetornarErrorGeneracion("Error al generar el certificado");
            }

            // 4. Procesar según formato de salida
            return await ProcesarSegunFormatoAsync(request, certificadoGenerado, cancellationToken);
        }
        catch (Exception ex)
        {
            return RetornarError($"Error al generar certificado: {ex.Message}");
        }
    }

    /// <summary>
    /// Procesa el certificado según el formato configurado (HTML o PDF)
    /// </summary>
    private async Task<OrquestarGeneracionCertificadoResponse> ProcesarSegunFormatoAsync(
        GenerarCertificadoRequest request,
        GenerarCertificadoResponse certificadoGenerado,
        CancellationToken cancellationToken)
    {
        var formatoSalida = ObtenerFormatoSalida();

        if (EsFormatoPdf(formatoSalida))
        {
            return await ProcesarSalidaPdfAsync(request, certificadoGenerado, cancellationToken);
        }

        return RetornarCertificadoHtml(certificadoGenerado);
    }

    /// <summary>
    /// Procesa la salida en formato PDF
    /// </summary>
    private async Task<OrquestarGeneracionCertificadoResponse> ProcesarSalidaPdfAsync(
        GenerarCertificadoRequest request,
        GenerarCertificadoResponse certificadoGenerado,
        CancellationToken cancellationToken)
    {
        var pdfBytes = await _procesarSalidaPdfCasoDeUso.EjecutarAsync(
            request,
            certificadoGenerado,
            cancellationToken);

        var nombreArchivo = ObtenerNombreArchivoPdf(request);

        return new OrquestarGeneracionCertificadoResponse(
            EsExitoso: true,
            PdfBytes: pdfBytes,
            CertificadoGenerado: null,
            Formato: "pdf",
            Mensaje: "Certificado generado exitosamente en PDF",
            NombreArchivoPdf: nombreArchivo);
    }

    /// <summary>
    /// Obtiene el formato de salida configurado
    /// </summary>
    private string? ObtenerFormatoSalida() =>
        _configuration["Certificado:FormatoSalidaPorDefecto"];

    /// <summary>
    /// Verifica si el formato es PDF
    /// </summary>
    private static bool EsFormatoPdf(string? formato) =>
        formato?.ToLowerInvariant() == "pdf";

    /// <summary>
    /// Genera el nombre del archivo PDF
    /// </summary>
    private static string ObtenerNombreArchivoPdf(GenerarCertificadoRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.NumeroCertificado))
        {
            return $"{request.NumeroCertificado}{ExtensionPdf}";
        }

        var identificacion = request.NumeroIdentificacion ?? "sin_identificacion";
        return $"certificado_{identificacion}_{DateTime.UtcNow:yyyyMMddHHmmss}{ExtensionPdf}";
    }

    /// <summary>
    /// Enriquece el request con información del token si es necesario
    /// </summary>
    private static GenerarCertificadoRequest EnriquecerRequestDesdeToken(
        GenerarCertificadoRequest request,
        long? idAffinityDelToken)
    {
        if (!request.idEmpresa.HasValue && idAffinityDelToken.HasValue)
        {
            request = request with { idEmpresa = idAffinityDelToken.Value };
        }

        return request;
    }

    /// <summary>
    /// Retorna respuesta exitosa con certificado existente del almacenamiento
    /// </summary>
    private static OrquestarGeneracionCertificadoResponse RetornarCertificadoExistente(
        byte[] pdfBytes,
        GenerarCertificadoRequest request) =>
        new(
            EsExitoso: true,
            PdfBytes: pdfBytes,
            CertificadoGenerado: null,
            Formato: null,
            Mensaje: "Certificado obtenido del almacenamiento",
            NombreArchivoPdf: ObtenerNombreArchivoPdf(request));

    /// <summary>
    /// Retorna respuesta exitosa con certificado generado en HTML
    /// </summary>
    private static OrquestarGeneracionCertificadoResponse RetornarCertificadoHtml(
        GenerarCertificadoResponse certificadoGenerado) =>
        new(
            EsExitoso: true,
            PdfBytes: null,
            CertificadoGenerado: certificadoGenerado,
            Formato: "html",
            Mensaje: "Certificado generado exitosamente en HTML");

    /// <summary>
    /// Retorna respuesta de error en generación
    /// </summary>
    private static OrquestarGeneracionCertificadoResponse RetornarErrorGeneracion(string mensaje) =>
        new(
            EsExitoso: false,
            PdfBytes: null,
            CertificadoGenerado: null,
            Formato: null,
            Mensaje: mensaje);

    /// <summary>
    /// Retorna respuesta de error genérica
    /// </summary>
    private static OrquestarGeneracionCertificadoResponse RetornarError(string mensaje) =>
        new(
            EsExitoso: false,
            PdfBytes: null,
            CertificadoGenerado: null,
            Formato: null,
            Mensaje: mensaje);

    /// <summary>
    /// Orquesta el ciclo completo desde una venta existente.
    /// El IdAffinity se obtiene automáticamente desde CompaniaNegocio usando el IdCompania de la venta mediante gRPC.
    /// </summary>
    public async Task<OrquestarGeneracionCertificadoResponse> EjecutarDesdeVentaAsync(
        GenerarCertificadoDesdeVentaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // 1. Enriquecer el request desde la venta (incluye obtener IdAffinity mediante gRPC)
            var requestEnriquecido = await _enriquecerRequestServicio.EnriquecerDesdeVentaAsync(
                request,
                cancellationToken);

            // 2. Ejecutar el flujo normal con el request enriquecido
            // No se necesita idAffinityDelToken porque ya está en el request enriquecido
            return await EjecutarAsync(requestEnriquecido, null, cancellationToken);
        }
        catch (Exception ex)
        {
            return RetornarError($"Error al generar certificado desde venta: {ex.Message}");
        }
    }

    /// <summary>
    /// Orquesta el ciclo completo desde una venta existente con registro en Affinity.
    /// Consulta el catálogo de planes para determinar si usar registrar-persona o registrar-bienes.
    /// Obtiene el número de certificado y el id de contrato desde Affinity.
    /// </summary>
    public async Task<OrquestarGeneracionCertificadoResponse> EjecutarDesdeVentaConRegistroAsync(
        GenerarCertificadoDesdeVentaRequest request,
        Guid? idUsuario,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // 1. Enriquecer el request desde la venta con registro en Affinity
            var requestEnriquecido = await _enriquecerRequestServicio.EnriquecerDesdeVentaConRegistroAsync(
                request,
                idUsuario,
                cancellationToken);

            // 2. Ejecutar el flujo normal con el request enriquecido
            return await EjecutarAsync(requestEnriquecido, null, cancellationToken);
        }
        catch (Exception ex)
        {
            // Si el error viene de Affinity (contiene JSON de error de validación), devolverlo directamente
            if (ex.Message.TrimStart().StartsWith("{") && ex.Message.Contains("\"errors\"") && ex.Message.Contains("\"status\""))
            {
                return RetornarError(ex.Message);
            }
            
            return RetornarError($"Error al generar certificado desde venta con registro: {ex.Message}");
        }
    }
}
