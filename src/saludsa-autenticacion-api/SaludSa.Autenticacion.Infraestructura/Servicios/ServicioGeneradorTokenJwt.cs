using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;

namespace SaludSa.Autenticacion.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de generación de tokens JWT usando System.IdentityModel.Tokens.Jwt.
/// </summary>
public class ServicioGeneradorTokenJwt : IServicioGeneradorToken
{
    private readonly IProveedorConfiguracionJwt _proveedorJwt;
    private readonly JwtSecurityTokenHandler _tokenHandler;

    public ServicioGeneradorTokenJwt(
        IProveedorConfiguracionJwt proveedorJwt)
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

        var secretKey = _proveedorJwt.ObtenerSecretKeyAsync().GetAwaiter().GetResult();
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));

        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var expiresMinutes = _proveedorJwt.ObtenerAccessTokenExpirationMinutesAsync().GetAwaiter().GetResult();
        var issuer = _proveedorJwt.ObtenerIssuerAsync().GetAwaiter().GetResult();
        var audience = _proveedorJwt.ObtenerAudienceAsync().GetAwaiter().GetResult();

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expiresMinutes),
            signingCredentials: credentials
        );

        return _tokenHandler.WriteToken(token);
    }

    public string GenerarRefreshToken()
    {
        var randomNumber = new byte[64];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomNumber);
        return Convert.ToBase64String(randomNumber);
    }

    public IDictionary<string, string>? ValidarAccessToken(string accessToken)
    {
        try
        {
            var secretKey = _proveedorJwt.ObtenerSecretKeyAsync().GetAwaiter().GetResult();
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));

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
                IssuerSigningKey = key,
                ClockSkew = TimeSpan.Zero
            };

            var principal = _tokenHandler.ValidateToken(accessToken, validationParameters, out _);

            var claims = new Dictionary<string, string>();
            foreach (var claim in principal.Claims)
            {
                claims[claim.Type] = claim.Value;
            }

            return claims;
        }
        catch
        {
            return null;
        }
    }

    public Guid? ExtraerIdUsuario(string accessToken)
    {
        try
        {
            var token = _tokenHandler.ReadJwtToken(accessToken);
            var subClaim = token.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Sub);
            
            if (subClaim != null && Guid.TryParse(subClaim.Value, out var idUsuario))
            {
                return idUsuario;
            }

            return null;
        }
        catch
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
            var token = _tokenHandler.ReadJwtToken(accessToken);
            var idCompaniaClaim = token.Claims.FirstOrDefault(c => c.Type == "id_compania");
            
            if (idCompaniaClaim != null && Guid.TryParse(idCompaniaClaim.Value, out var idCompania))
            {
                return idCompania;
            }

            return null;
        }
        catch
        {
            return null;
        }
    }
}
