namespace SaludSa.Compartido.Infraestructura.Conexiones.Servicios;

/// <summary>
/// Servicio para encriptación y desencriptación de datos sensibles
/// </summary>
public interface IServicioEncriptacion
{
    /// <summary>
    /// Encripta un texto usando AES
    /// </summary>
    string Encriptar(string textoPlano);

    /// <summary>
    /// Desencripta un texto usando AES
    /// </summary>
    string Desencriptar(string textoEncriptado);

    /// <summary>
    /// Genera un token aleatorio seguro
    /// </summary>
    string GenerarTokenSeguro(int longitudBytes = 32);
}
