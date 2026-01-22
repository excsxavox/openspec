using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Interfaz para procesar la salida en formato PDF del certificado
/// </summary>
public interface IProcesarSalidaPdfCasoDeUso
{
    /// <summary>
    /// Procesa la generación del certificado en formato PDF
    /// </summary>
    Task<byte[]> EjecutarAsync(
        GenerarCertificadoRequest request,
        GenerarCertificadoResponse certificadoGenerado,
        CancellationToken cancellationToken = default);
}
