using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;

namespace SaludSa.Autenticacion.Infraestructura.Servicios;

/// <summary>
/// Servicio de generación de tokens usando JWE (JSON Web Encryption) estándar RFC 7516.
/// Genera tokens encriptados con algoritmo A256GCMKW + A256CBC-HS512.
/// </summary>
public class ServicioGeneradorTokenJwtEncriptado : IServicioGeneradorToken
{
    private readonly IProveedorConfiguracionJwt _proveedorJwt;
    private readonly JwtSecurityTokenHandler _tokenHandler;

    /// <summary>
    /// Inicializa una nueva instancia del servicio de generación de tokens JWE.
    /// </summary>
    public ServicioGeneradorTokenJwtEncriptado(IProveedorConfiguracionJwt proveedorJwt)
    {
        _proveedorJwt = proveedorJwt;
        _tokenHandler = new JwtSecurityTokenHandler();
    }

    public string GenerarAccessToken(
        Guid idUsuario,
        string correo,
        string tipoUsuario,
        Guid? idCompania = null,
        string? nombreCompleto = null,
        Guid? idSesion = null,
        int? idAffinity = null)
    {
        try
        {
            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, idUsuario.ToString()),
                new(JwtRegisteredClaimNames.Email, correo),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new("tipo_usuario", tipoUsuario)
            };

            if (idCompania.HasValue)
            {
                claims.Add(new Claim("id_compania", idCompania.Value.ToString()));
            }

            if (!string.IsNullOrEmpty(nombreCompleto))
            {
                claims.Add(new Claim(JwtRegisteredClaimNames.Name, nombreCompleto));
            }

            if (idSesion.HasValue)
            {
                claims.Add(new Claim("id_sesion", idSesion.Value.ToString()));
            }

            if (idAffinity.HasValue)
            {
                claims.Add(new Claim("id_affinity", idAffinity.Value.ToString()));
            }

            // Obtener claves desde Key Vault
            var secretKey = _proveedorJwt.ObtenerSecretKeyAsync().GetAwaiter().GetResult();
            
            // Para firma usar la clave original
            var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
            
            // Para JWE con A256KW, la clave debe ser exactamente 256 bits (32 bytes)
            var encryptingKeyBytes = DerivarClave256Bits(secretKey);
            var encryptingKey = new SymmetricSecurityKey(encryptingKeyBytes);

            var expiresMinutes = _proveedorJwt.ObtenerAccessTokenExpirationMinutesAsync().GetAwaiter().GetResult();
            var issuer = _proveedorJwt.ObtenerIssuerAsync().GetAwaiter().GetResult();
            var audience = _proveedorJwt.ObtenerAudienceAsync().GetAwaiter().GetResult();

            // Crear descriptor del token con encriptación (JWE)
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddMinutes(expiresMinutes),
                Issuer = issuer,
                Audience = audience,
                SigningCredentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256),
                // JWE: Encriptación del token
                EncryptingCredentials = new EncryptingCredentials(
                    encryptingKey,
                    SecurityAlgorithms.Aes256KW,
                    SecurityAlgorithms.Aes256CbcHmacSha512)
            };

            var token = _tokenHandler.CreateToken(tokenDescriptor);
            return _tokenHandler.WriteToken(token);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Error al generar JWE para usuario", ex);
        }
    }

    public string GenerarRefreshToken()
    {
        var randomNumber = new byte[64];
        using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
        rng.GetBytes(randomNumber);
        return Convert.ToBase64String(randomNumber);
    }

    public IDictionary<string, string>? ValidarAccessToken(string accessToken)
    {
        try
        {
            var secretKey = _proveedorJwt.ObtenerSecretKeyAsync().GetAwaiter().GetResult();
            
            // Para firma usar la clave original
            var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
            
            // Para JWE, usar la clave derivada de 256 bits para desencriptación
            var decryptionKeyBytes = DerivarClave256Bits(secretKey);
            var decryptionKey = new SymmetricSecurityKey(decryptionKeyBytes);

            var issuer = _proveedorJwt.ObtenerIssuerAsync().GetAwaiter().GetResult();
            var audience = _proveedorJwt.ObtenerAudienceAsync().GetAwaiter().GetResult();

            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = issuer,
                ValidAudience = audience,
                IssuerSigningKey = signingKey,
                // JWE: Configurar la clave para desencriptar
                TokenDecryptionKey = decryptionKey,
                ClockSkew = TimeSpan.Zero
            };

            var principal = _tokenHandler.ValidateToken(accessToken, validationParameters, out _);

            var claims = new Dictionary<string, string>();
            foreach (var claim in principal.Claims)
            {
                // Mapear nombres completos de esquema a nombres cortos JWT
                var claimType = claim.Type switch
                {
                    "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier" => "sub",
                    "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress" => "email",
                    "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name" => "name",
                    _ => claim.Type
                };
                claims[claimType] = claim.Value;
            }

            return claims;
        }
        catch (SecurityTokenException)
        {
            return null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public Guid? ExtraerIdUsuario(string accessToken)
    {
        try
        {
            // Para JWE: desencriptar y validar firma del JWT interno (misma clave que ValidarAccessToken)
            var secretKey = _proveedorJwt.ObtenerSecretKeyAsync().GetAwaiter().GetResult();
            
            // Para firma usar la clave original
            var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
            
            // Para JWE, usar la clave derivada de 256 bits para desencriptación
            var decryptionKeyBytes = DerivarClave256Bits(secretKey);
            var decryptionKey = new SymmetricSecurityKey(decryptionKeyBytes);

            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuer = false,
                ValidateAudience = false,
                ValidateLifetime = false,
                ValidateIssuerSigningKey = false,
                IssuerSigningKey = signingKey,
                TokenDecryptionKey = decryptionKey
            };

            var principal = _tokenHandler.ValidateToken(accessToken, validationParameters, out _);
            // Buscar el claim 'sub' tanto por nombre corto como por nombre completo de esquema
            var subClaim = principal.Claims.FirstOrDefault(c =>
                c.Type == JwtRegisteredClaimNames.Sub ||
                c.Type == ClaimTypes.NameIdentifier);

            if (subClaim != null && Guid.TryParse(subClaim.Value, out var idUsuario))
            {
                return idUsuario;
            }

            return null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Extrae el ID del tenant (relación de negocio) de un access token sin validar la firma.
    /// NOTA: Aunque el método se llama ExtraerIdCompania por compatibilidad, el valor devuelto es IdTenant de CompaniaNegocio,
    /// no IdCompania directo de la tabla Companias. El claim id_compania en el token contiene IdTenant.
    /// </summary>
    public Guid? ExtraerIdCompania(string accessToken)
    {
        try
        {
            // Para JWE necesitamos desencriptar primero
            var secretKey = _proveedorJwt.ObtenerSecretKeyAsync().GetAwaiter().GetResult();
            
            // Para firma usar la clave original
            var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
            
            // Para JWE, usar la clave derivada de 256 bits para desencriptación
            var decryptionKeyBytes = DerivarClave256Bits(secretKey);
            var decryptionKey = new SymmetricSecurityKey(decryptionKeyBytes);

            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuer = false,
                ValidateAudience = false,
                ValidateLifetime = false,
                ValidateIssuerSigningKey = false,
                IssuerSigningKey = signingKey,
                TokenDecryptionKey = decryptionKey
            };

            var principal = _tokenHandler.ValidateToken(accessToken, validationParameters, out _);
            var idCompaniaClaim = principal.Claims.FirstOrDefault(c => c.Type == "id_compania");

            if (idCompaniaClaim != null && Guid.TryParse(idCompaniaClaim.Value, out var idCompania))
            {
                return idCompania;
            }

            return null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Normaliza el tipo de claim a nombres cortos para que el diccionario devuelto use claves consistentes
    /// (el handler puede mapear "sub" a ClaimTypes.NameIdentifier al validar).
    /// </summary>
    private static string NormalizarTipoClaim(string tipoClaim)
    {
        return tipoClaim switch
        {
            ClaimTypes.NameIdentifier => JwtRegisteredClaimNames.Sub,
            ClaimTypes.Email => JwtRegisteredClaimNames.Email,
            ClaimTypes.Name => JwtRegisteredClaimNames.Name,
            _ => tipoClaim
        };
    }

    /// <summary>
    /// Deriva una clave de exactamente 256 bits (32 bytes) desde cualquier string.
    /// Usa SHA256 para garantizar longitud consistente.
    /// </summary>
    private static byte[] DerivarClave256Bits(string clave)
    {
        return SHA256.HashData(Encoding.UTF8.GetBytes(clave));
    }
}

