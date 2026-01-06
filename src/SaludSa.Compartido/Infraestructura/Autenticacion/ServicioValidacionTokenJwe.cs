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


            // Primero, leer el token sin validar para verificar si es JWE
            var jwtToken = _tokenHandler.ReadToken(token);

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
                ClockSkew = TimeSpan.Zero
            };

            // Validar y desencriptar
            var principal = _tokenHandler.ValidateToken(token, validationParameters, out var validatedToken);

            
            // Log de identidades y claims
            foreach (var identity in principal.Identities)
            {
            }
            
            // Log de claims para debugging
            var allClaims = principal.Claims.ToList();
            
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                var claimsStr = allClaims.Select(c => $"{c.Type}={c.Value}");
            }
            
            return principal;
        }
        catch (SecurityTokenExpiredException ex)
        {
            _logger.LogWarning("Token expirado: {Message}", ex.Message);
            return null;
        }
        catch (SecurityTokenDecryptionFailedException ex)
        {
            _logger.LogWarning("Error al desencriptar token JWE: {Message}. Verifique que la clave secreta sea correcta.", ex.Message);
            return null;
        }
        catch (SecurityTokenInvalidSignatureException ex)
        {
            _logger.LogWarning("Firma del token inválida: {Message}. Verifique que la clave secreta coincida con la usada para firmar el token.", ex.Message);
            return null;
        }
        catch (SecurityTokenInvalidAudienceException ex)
        {
            _logger.LogWarning("Audience del token inválido. Esperado: {ExpectedAudience}, Recibido: {ActualAudience}", _audience, ex.InvalidAudience);
            return null;
        }
        catch (SecurityTokenInvalidIssuerException ex)
        {
            _logger.LogWarning("Issuer del token inválido. Esperado: {ExpectedIssuer}, Recibido: {ActualIssuer}", _issuer, ex.InvalidIssuer);
            return null;
        }
        catch (SecurityTokenException ex)
        {
            _logger.LogWarning("Token inválido: {Message}", ex.Message);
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

        // Obtener el nombre del secreto desde configuración
        var secretName = _configuration["KeyVault:JwtSecretKey"] 
            ?? throw new InvalidOperationException("KeyVault:JwtSecretKey no está configurado");


        // Obtener desde Key Vault
        _jwtSecretCache = _keyVault.ObtenerSecretoAsync(secretName).GetAwaiter().GetResult();

        if (string.IsNullOrEmpty(_jwtSecretCache))
        {
            throw new InvalidOperationException($"No se pudo obtener el secreto {secretName} desde Key Vault");
        }

        return _jwtSecretCache;
    }

    private static byte[] DerivarClave256Bits(string clave)
    {
        using var sha256 = SHA256.Create();
        return sha256.ComputeHash(Encoding.UTF8.GetBytes(clave));
    }
}
