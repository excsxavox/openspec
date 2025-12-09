using System.Security.Cryptography;
using System.Text;

namespace SaludSa.Compartido.Infraestructura.Conexiones.Servicios;

/// <summary>
/// Implementación del servicio de encriptación usando AES
/// </summary>
public class ServicioEncriptacion : IServicioEncriptacion
{
    private readonly byte[] _clave;
    private readonly byte[] _iv;

    public ServicioEncriptacion(string claveEncriptacion)
    {
        if (string.IsNullOrEmpty(claveEncriptacion))
            throw new ArgumentException("La clave de encriptación es requerida", nameof(claveEncriptacion));

        // Generar clave de 256 bits desde la clave proporcionada
        using var sha256 = SHA256.Create();
        _clave = sha256.ComputeHash(Encoding.UTF8.GetBytes(claveEncriptacion));
        
        // IV fijo derivado de la clave (en producción considerar IV aleatorio por mensaje)
        _iv = sha256.ComputeHash(_clave).Take(16).ToArray();
    }

    public string Encriptar(string textoPlano)
    {
        if (string.IsNullOrEmpty(textoPlano))
            throw new ArgumentException("El texto plano no puede ser nulo o vacío", nameof(textoPlano));

        using var aes = Aes.Create();
        aes.Key = _clave;
        aes.IV = _iv;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;

        using var encriptador = aes.CreateEncryptor();
        var bytesPlano = Encoding.UTF8.GetBytes(textoPlano);
        var bytesEncriptados = encriptador.TransformFinalBlock(bytesPlano, 0, bytesPlano.Length);
        
        return Convert.ToBase64String(bytesEncriptados);
    }

    public string Desencriptar(string textoEncriptado)
    {
        if (string.IsNullOrEmpty(textoEncriptado))
            throw new ArgumentException("El texto encriptado no puede ser nulo o vacío", nameof(textoEncriptado));

        try
        {
            using var aes = Aes.Create();
            aes.Key = _clave;
            aes.IV = _iv;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            using var desencriptador = aes.CreateDecryptor();
            var bytesEncriptados = Convert.FromBase64String(textoEncriptado);
            var bytesDesencriptados = desencriptador.TransformFinalBlock(bytesEncriptados, 0, bytesEncriptados.Length);
            
            return Encoding.UTF8.GetString(bytesDesencriptados);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Error al desencriptar el texto", ex);
        }
    }

    public string GenerarTokenSeguro(int longitudBytes = 32)
    {
        if (longitudBytes < 16)
            throw new ArgumentException("La longitud mínima es 16 bytes", nameof(longitudBytes));

        var bytes = new byte[longitudBytes];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(bytes);
        
        return Convert.ToBase64String(bytes);
    }
}
