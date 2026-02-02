using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.Infraestructura.Autenticacion;

/// <summary>
/// Adaptador de infraestructura para validar tokens JWE (JSON Web Encryption).
/// Implementa el puerto IServicioValidacionToken para desencriptar y validar tokens JWT.
/// Obtiene la configuración JWT desde Azure Key Vault mediante IProveedorConfiguracionJwt.
/// </summary>
public class ServicioValidacionTokenJwe : IServicioValidacionToken
{
    private readonly IProveedorConfiguracionJwt _proveedorJwt;
    private readonly JwtSecurityTokenHandler _tokenHandler;
    private readonly ILoggerPort _logger;

    public ServicioValidacionTokenJwe(
        IProveedorConfiguracionJwt proveedorJwt,
        ILoggerPort logger)
    {
        _proveedorJwt = proveedorJwt;
        _tokenHandler = new JwtSecurityTokenHandler();
        _logger = logger;
    }

    public ClaimsPrincipal? ValidarToken(string token)
    {
        try
        {
            // Obtener configuración desde Key Vault mediante el proveedor
            var jwtSecret = _proveedorJwt.ObtenerSecretKeyAsync().GetAwaiter().GetResult();
            var issuer = _proveedorJwt.ObtenerIssuerAsync().GetAwaiter().GetResult();
            var audience = _proveedorJwt.ObtenerAudienceAsync().GetAwaiter().GetResult();

            var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret));
            var decryptionKeyBytes = DerivarClave256Bits(jwtSecret);
            var decryptionKey = new SymmetricSecurityKey(decryptionKeyBytes);

            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = issuer,
                ValidAudience = audience,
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
            _logger.Error("Error al validar token JWE - Token expirado", ex);
            return null;
        }
        catch (SecurityTokenInvalidIssuerException ex)
        {
            _logger.Error("Error al validar token JWE - Issuer inválido", ex);
            return null;
        }
        catch (SecurityTokenInvalidAudienceException ex)
        {
            _logger.Error("Error al validar token JWE - Audience inválido", ex);
            return null;
        }
        catch (SecurityTokenDecryptionFailedException ex)
        {
            _logger.Error("Error al validar token JWE - Fallo al desencriptar", ex);
            return null;
        }
        catch (SecurityTokenInvalidSignatureException ex)
        {
            _logger.Error("Error al validar token JWE - Firma inválida", ex);
            return null;
        }
        catch (SecurityTokenException ex)
        {
            _logger.Error("Error al validar token JWE", ex);
            return null;
        }
        catch (Exception ex)
        {
            _logger.Error("Error inesperado al validar token JWE", ex);
            return null;
        }
    }

    private static byte[] DerivarClave256Bits(string clave)
    {
        return SHA256.HashData(Encoding.UTF8.GetBytes(clave));
    }
}
