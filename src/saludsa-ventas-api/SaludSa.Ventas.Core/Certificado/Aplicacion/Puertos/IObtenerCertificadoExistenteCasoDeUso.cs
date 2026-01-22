namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Interfaz para obtener un certificado existente del almacenamiento
/// </summary>
public interface IObtenerCertificadoExistenteCasoDeUso
{
    /// <summary>
    /// Obtiene un certificado existente si ya fue generado anteriormente
    /// </summary>
    Task<byte[]?> ObtenerAsync(
        Guid? idVentas,
        string numeroCertificado,
        CancellationToken cancellationToken = default);
}
