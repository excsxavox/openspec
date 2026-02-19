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
    /// Orquesta el ciclo completo desde una venta existente: obtener datos → enriquecer → generar → persistir.
    /// El IdAffinity se obtiene automáticamente desde CompaniaNegocio usando el IdCompania de la venta mediante gRPC.
    /// </summary>
    Task<OrquestarGeneracionCertificadoResponse> EjecutarDesdeVentaAsync(
        GenerarCertificadoDesdeVentaRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Orquesta el ciclo completo desde una venta existente con registro en Affinity.
    /// Consulta el catálogo de planes para determinar si usar registrar-persona o registrar-bienes.
    /// Obtiene el número de certificado y el id de contrato desde Affinity.
    /// </summary>
    Task<OrquestarGeneracionCertificadoResponse> EjecutarDesdeVentaConRegistroAsync(
        GenerarCertificadoDesdeVentaRequest request,
        Guid? idUsuario,
        Guid? idCompaniaDelToken,
        long? idAffinityUsuario = null,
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
