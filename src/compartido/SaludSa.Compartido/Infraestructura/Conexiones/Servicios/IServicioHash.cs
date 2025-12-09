namespace SaludSa.Compartido.Infraestructura.Conexiones.Servicios;

/// <summary>
/// Servicio para generación de hashes criptográficos
/// </summary>
public interface IServicioHash
{
    /// <summary>
    /// Genera un hash SHA-256 de un texto
    /// </summary>
    string GenerarSha256(string texto);

    /// <summary>
    /// Genera un hash SHA-512 de un texto
    /// </summary>
    string GenerarSha512(string texto);

    /// <summary>
    /// Verifica si un texto coincide con un hash SHA-256
    /// </summary>
    bool VerificarSha256(string texto, string hash);

    /// <summary>
    /// Verifica si un texto coincide con un hash SHA-512
    /// </summary>
    bool VerificarSha512(string texto, string hash);
}
