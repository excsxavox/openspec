using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace SaludSa.Usuarios.Api.Infraestructura;

/// <summary>
/// Handler de autenticación para desarrollo que siempre permite el acceso
/// </summary>
public class DesarrolloAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public DesarrolloAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        // Crear un usuario autenticado por defecto para desarrollo
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new Claim("sub", Guid.NewGuid().ToString()),
            new Claim("id_compania", Guid.NewGuid().ToString()),
            new Claim("email", "dev@saludsa.com"),
            new Claim("name", "Usuario Desarrollo")
        };

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
