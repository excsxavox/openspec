using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Logging.KeyVault;

namespace SaludSa.Compartido.Infraestructura.Autenticacion;

/// <summary>
/// Adaptador de infraestructura para validar tokens JWE (JSON Web Encryption).
/// Implementa el puerto IServicioValidacionToken para desencriptar y validar tokens JWT.
/// Obtiene la clave secreta desde Azure Key Vault.
/// </summary>
public class ServicioValidacionTokenJwe : IServicioValidacionToken
{
    private readonly IConfiguration _configuration;
    private readonly IServicioKeyVault _keyVault;
    private readonly JwtSecurityTokenHandler _tokenHandler;
    private readonly ILogger<ServicioValidacionTokenJwe> _logger;
    private readonly string _issuer;
    private readonly string _audience;
    private string? _jwtSecretCache;

    public ServicioValidacionTokenJwe(
        IConfiguration configuration,
        IServicioKeyVault keyVault,
        ILogger<ServicioValidacionTokenJwe> logger)
    {
        _configuration = configuration;
        _keyVault = keyVault;
        _logger = logger;
        _tokenHandler = new JwtSecurityTokenHandler();

        // Obtener configuración JWT
        _issuer = configuration["Jwt:Issuer"] 
            ?? throw new InvalidOperationException("Jwt:Issuer no está configurado");
        _audience = configuration["Jwt:Audience"] 
            ?? throw new InvalidOperationException("Jwt:Audience no está configurado");
    }

    public ClaimsPrincipal? ValidarToken(string token)
    {
        try
        {

            // Obtener clave desde Key Vault (con caché)
            var jwtSecret = ObtenerJwtSecret();

            var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret));
            var decryptionKeyBytes = DerivarClave256Bits(jwtSecret);
            var decryptionKey = new SymmetricSecurityKey(decryptionKeyBytes);


            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = _issuer,
                ValidAudience = _audience,
                IssuerSigningKey = signingKey,
                TokenDecryptionKey = decryptionKey,
                ClockSkew = TimeSpan.FromMinutes(5) // Permitir 5 minutos de diferencia de reloj entre servidores
            };

            // Validar y desencriptar
            var principal = _tokenHandler.ValidateToken(token, validationParameters, out _);

            return principal;
        }
        catch (SecurityTokenExpiredException ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Token expirado: {Message}", ex.Message);
            }
            return null;
        }
        catch (SecurityTokenDecryptionFailedException ex)
        {
            _logger.LogWarning(ex, "Error al desencriptar token JWE: {Message}. Verifique que la clave secreta sea correcta.", ex.Message);
            return null;
        }
        catch (SecurityTokenInvalidSignatureException ex)
        {
            _logger.LogWarning(ex, "Firma del token inválida: {Message}. Verifique que la clave secreta coincida con la usada para firmar el token.", ex.Message);
            return null;
        }
        catch (SecurityTokenInvalidAudienceException ex)
        {
            _logger.LogWarning(ex, "Audience del token inválido. Esperado: {ExpectedAudience}, Recibido: {ActualAudience}", _audience, ex.InvalidAudience);
            return null;
        }
        catch (SecurityTokenInvalidIssuerException ex)
        {
            _logger.LogWarning(ex, "Issuer del token inválido. Esperado: {ExpectedIssuer}, Recibido: {ActualIssuer}", _issuer, ex.InvalidIssuer);
            return null;
        }
        catch (SecurityTokenException ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Token inválido: {Message}", ex.Message);
            }
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al validar token JWE: {Message}", ex.Message);
            return null;
        }
    }

    private string ObtenerJwtSecret()
    {
        // Usar caché para evitar llamadas repetidas a Key Vault
        if (!string.IsNullOrEmpty(_jwtSecretCache))
        {
            return _jwtSecretCache;
        }

        // Primero intentar obtener desde configuración local (desarrollo)
        var secretLocal = _configuration["Jwt:SecretKey"];
        if (!string.IsNullOrEmpty(secretLocal))
        {
            _jwtSecretCache = secretLocal;
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("JWT Secret obtenido desde configuración local (Jwt:SecretKey)");
            }
            return _jwtSecretCache;
        }

        // Si no está en configuración local, intentar obtener desde Key Vault
        try
        {
            var secretName = _configuration["KeyVault:JwtSecretKey"] 
                ?? throw new InvalidOperationException("KeyVault:JwtSecretKey no está configurado y Jwt:SecretKey tampoco está disponible");

            // Obtener desde Key Vault
            _jwtSecretCache = _keyVault.ObtenerSecretoAsync(secretName).GetAwaiter().GetResult();

            if (string.IsNullOrEmpty(_jwtSecretCache))
            {
                throw new InvalidOperationException($"No se pudo obtener el secreto {secretName} desde Key Vault");
            }

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("JWT Secret obtenido desde Key Vault");
            }

            return _jwtSecretCache;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error al obtener JWT Secret desde Key Vault. Intentando usar configuración local como fallback.");
            
            // Fallback final: intentar obtener desde configuración local con otro nombre
            var fallbackSecret = _configuration["Jwt:SecretKey"];
            if (!string.IsNullOrEmpty(fallbackSecret))
            {
                _jwtSecretCache = fallbackSecret;
                _logger.LogWarning("Usando JWT Secret desde configuración local como fallback");
                return _jwtSecretCache;
            }

            throw new InvalidOperationException(
                "No se pudo obtener el JWT Secret ni desde Key Vault ni desde configuración local. " +
                "Configure Jwt:SecretKey en appsettings.json para desarrollo local.", ex);
        }
    }

    private static byte[] DerivarClave256Bits(string clave)
    {
        return SHA256.HashData(Encoding.UTF8.GetBytes(clave));
    }
}
