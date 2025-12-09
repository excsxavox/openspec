using System.Security.Cryptography;
using System.Text;

namespace SaludSa.Compartido.Infraestructura.Conexiones.Servicios;

/// <summary>
/// Implementación del servicio de hash
/// </summary>
public class ServicioHash : IServicioHash
{
    public string GenerarSha256(string texto)
    {
        if (string.IsNullOrEmpty(texto))
            throw new ArgumentException("El texto no puede ser nulo o vacío", nameof(texto));

        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(texto);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public string GenerarSha512(string texto)
    {
        if (string.IsNullOrEmpty(texto))
            throw new ArgumentException("El texto no puede ser nulo o vacío", nameof(texto));

        using var sha512 = SHA512.Create();
        var bytes = Encoding.UTF8.GetBytes(texto);
        var hash = sha512.ComputeHash(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public bool VerificarSha256(string texto, string hash)
    {
        if (string.IsNullOrEmpty(texto) || string.IsNullOrEmpty(hash))
            return false;

        var hashCalculado = GenerarSha256(texto);
        return string.Equals(hashCalculado, hash, StringComparison.OrdinalIgnoreCase);
    }

    public bool VerificarSha512(string texto, string hash)
    {
        if (string.IsNullOrEmpty(texto) || string.IsNullOrEmpty(hash))
            return false;

        var hashCalculado = GenerarSha512(texto);
        return string.Equals(hashCalculado, hash, StringComparison.OrdinalIgnoreCase);
    }
}
