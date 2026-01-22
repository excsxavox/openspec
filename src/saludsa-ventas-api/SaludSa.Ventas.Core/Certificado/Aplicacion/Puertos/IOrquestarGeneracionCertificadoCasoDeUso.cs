using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Interfaz para orquestar el ciclo completo de generación de certificados
/// </summary>
public interface IOrquestarGeneracionCertificadoCasoDeUso
{
    /// <summary>
    /// Orquesta el ciclo completo: enriquecer → obtener existente → generar → persistir
    /// </summary>
    Task<OrquestarGeneracionCertificadoResponse> EjecutarAsync(
        GenerarCertificadoRequest request,
        long? idAffinityDelToken,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Orquesta el ciclo completo desde una venta existente: obtener datos → enriquecer → generar → persistir
    /// </summary>
    Task<OrquestarGeneracionCertificadoResponse> EjecutarDesdeVentaAsync(
        GenerarCertificadoDesdeVentaRequest request,
        int? idAffinityDelToken,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Respuesta de la orquestación de generación de certificados
/// </summary>
public record OrquestarGeneracionCertificadoResponse(
    bool EsExitoso,
    byte[]? PdfBytes,
    GenerarCertificadoResponse? CertificadoGenerado,
    string? Formato,
    string? Mensaje,
    string? NombreArchivoPdf = null);
