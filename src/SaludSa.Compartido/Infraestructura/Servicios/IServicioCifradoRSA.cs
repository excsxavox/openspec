namespace SaludSa.Compartido.Infraestructura.Servicios;

/// <summary>
/// Servicio para cifrado y descifrado RSA usando claves almacenadas en Azure Key Vault
/// </summary>
public interface IServicioCifradoRsa
{
    /// <summary>
    /// Cifra un texto plano usando la clave pública RSA
    /// </summary>
    /// <param name="textoPlano">Texto a cifrar</param>
    /// <returns>Texto cifrado en Base64</returns>
    Task<string> CifrarAsync(string textoPlano);

    /// <summary>
    /// Descifra un texto cifrado usando la clave privada RSA
    /// </summary>
    /// <param name="textoCifrado">Texto cifrado en Base64</param>
    /// <returns>Texto descifrado</returns>
    Task<string> DescifrarAsync(string textoCifrado);

    /// <summary>
    /// Obtiene la clave pública RSA en formato PEM
    /// </summary>
    /// <returns>Clave pública en formato PEM</returns>
    Task<string> ObtenerClavePublicaAsync();

    /// <summary>
    /// Valida si un texto tiene el formato correcto de texto cifrado Base64
    /// </summary>
    /// <param name="textoCifrado">Texto a validar</param>
    /// <returns>True si el formato es válido</returns>
    Task<bool> ValidarTextoCifradoAsync(string textoCifrado);
}
