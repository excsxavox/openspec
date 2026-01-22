using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Interfaz para persistir un certificado generado
/// </summary>
public interface IPersistirCertificadoCasoDeUso
{
    /// <summary>
    /// Persiste el certificado en blob storage y base de datos si corresponde
    /// </summary>
    Task EjecutarAsync(
        GenerarCertificadoRequest request,
        byte[] pdfBytes,
        CancellationToken cancellationToken = default);
}
