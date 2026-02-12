using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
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
    private readonly ILogger<ServicioGeneradorTokenJwtEncriptado> _logger;

    public ServicioGeneradorTokenJwtEncriptado(
        IProveedorConfiguracionJwt proveedorJwt,
        ILogger<ServicioGeneradorTokenJwtEncriptado> logger)
    {
        _proveedorJwt = proveedorJwt;
        _tokenHandler = new JwtSecurityTokenHandler();
        _logger = logger;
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
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Generando JWE para usuario: {IdUsuario}", idUsuario);
            }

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
            var jweToken = _tokenHandler.WriteToken(token);

            if (_logger.IsEnabled(LogLevel.Debug))
            {
                var bytes = jweToken.Length;
                _logger.LogDebug("JWE generado exitosamente. Tamaño: {Bytes} bytes", bytes);
            }

            return jweToken;
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al generar JWE para usuario: {IdUsuario}, Mensaje: {Mensaje}", idUsuario, mensaje);
            }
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
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Validando JWE");
            }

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

            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("JWE validado exitosamente");
            }
            return claims;
        }
        catch (SecurityTokenException ex)
        {
            _logger.LogWarning(ex, "JWE inválido o expirado");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al validar JWE");
            return null;
        }
    }

    public Guid? ExtraerIdUsuario(string accessToken)
    {
        try
        {
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Extrayendo ID de usuario de JWE");
            }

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
                c.Type == "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier");

            if (subClaim != null && Guid.TryParse(subClaim.Value, out var idUsuario))
            {
                var clave = NormalizarTipoClaim(claim.Type);
                if (clave == JwtRegisteredClaimNames.Sub && Guid.TryParse(claim.Value, out var idUsuario))
                {
                    if (_logger.IsEnabled(LogLevel.Debug))
                    {
                        _logger.LogDebug("ID de usuario extraído: {IdUsuario}", idUsuario);
                    }
                    return idUsuario;
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error al extraer ID de usuario de JWE");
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
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Extrayendo ID del tenant (id_compania) de JWE");
            }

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
                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    _logger.LogDebug("ID del tenant extraído: {IdTenant}", idCompania);
                }
                return idCompania;
            }

            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("No se encontró ID del tenant (id_compania) en el token");
            }
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error al extraer ID del tenant de JWE");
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

