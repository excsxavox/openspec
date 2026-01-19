namespace SaludSa.Ventas.Core.Digitalizacion.Dominio.Servicios;

/// <summary>
/// Servicio para validar archivos de certificado
/// </summary>
public interface IServicioValidacionArchivo
{
    /// <summary>
    /// Valida el formato del archivo (PDF, JPG, PNG)
    /// </summary>
    (bool EsValido, string Mensaje) ValidarFormato(string nombreArchivo, string contentType);

    /// <summary>
    /// Valida el tamaño del archivo según configuración del sponsor
    /// </summary>
    Task<(bool EsValido, string Mensaje)> ValidarTamañoAsync(
        long tamañoBytes,
        long idSponsor,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Valida que el archivo no esté vacío ni corrupto
    /// </summary>
    Task<(bool EsValido, string Mensaje)> ValidarIntegridadAsync(
        Stream archivo,
        CancellationToken cancellationToken = default);
}

