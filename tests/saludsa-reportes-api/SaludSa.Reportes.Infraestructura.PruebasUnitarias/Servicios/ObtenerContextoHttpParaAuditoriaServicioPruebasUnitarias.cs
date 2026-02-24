using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Moq;
using Reportes.Infraestructura.Servicios;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerContextoHttpParaAuditoriaServicio"/>.
/// </summary>
public class ObtenerContextoHttpParaAuditoriaServicioPruebasUnitarias
{
    private readonly ObtenerContextoHttpParaAuditoriaServicio _servicio = new();

    [Fact]
    public void ObtenerIpCliente_ConContextNull_DeberiaRetornarNull()
    {
        var resultado = _servicio.ObtenerIpCliente(null);

        Assert.Null(resultado);
    }

    [Fact]
    public void ObtenerIpCliente_ConContextSinConnection_DeberiaRetornarNull()
    {
        var mockContext = new Mock<HttpContext>();
        mockContext.Setup(c => c.Connection).Returns(null as ConnectionInfo);

        var resultado = _servicio.ObtenerIpCliente(mockContext.Object);

        Assert.Null(resultado);
    }

    [Fact]
    public void ObtenerIpCliente_ConConnectionValida_DeberiaRetornarIp()
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse("192.168.1.100");

        var resultado = _servicio.ObtenerIpCliente(context);

        Assert.Equal("192.168.1.100", resultado);
    }

    [Fact]
    public void ObtenerIpCliente_ConRemoteIpAddressNull_DeberiaRetornarNull()
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = null;

        var resultado = _servicio.ObtenerIpCliente(context);

        Assert.Null(resultado);
    }

    [Fact]
    public void ObtenerUsuarioAuditoria_ConUserNull_DeberiaRetornarNull()
    {
        var resultado = _servicio.ObtenerUsuarioAuditoria(null);

        Assert.Null(resultado);
    }

    [Fact]
    public void ObtenerUsuarioAuditoria_ConClaimName_DeberiaRetornarNombre()
    {
        var claims = new[] { new Claim("name", "Juan Pérez") };
        var identity = new ClaimsIdentity(claims, "Test");
        var user = new ClaimsPrincipal(identity);

        var resultado = _servicio.ObtenerUsuarioAuditoria(user);

        Assert.Equal("Juan Pérez", resultado);
    }

    [Fact]
    public void ObtenerUsuarioAuditoria_ConClaimTypesName_DeberiaRetornarValor()
    {
        var claims = new[] { new Claim(ClaimTypes.Name, "Maria Garcia") };
        var identity = new ClaimsIdentity(claims, "Test");
        var user = new ClaimsPrincipal(identity);

        var resultado = _servicio.ObtenerUsuarioAuditoria(user);

        Assert.Equal("Maria Garcia", resultado);
    }

    [Fact]
    public void ObtenerUsuarioAuditoria_ConClaimTypesEmail_DeberiaRetornarEmail()
    {
        var claims = new[] { new Claim(ClaimTypes.Email, "usuario@empresa.com") };
        var identity = new ClaimsIdentity(claims, "Test");
        var user = new ClaimsPrincipal(identity);

        var resultado = _servicio.ObtenerUsuarioAuditoria(user);

        Assert.Equal("usuario@empresa.com", resultado);
    }

    [Fact]
    public void ObtenerUsuarioAuditoria_ConPlaceholderUsuario_DeberiaRetornarNull()
    {
        var claims = new[] { new Claim("name", "usuario") };
        var identity = new ClaimsIdentity(claims, "Test");
        var user = new ClaimsPrincipal(identity);

        var resultado = _servicio.ObtenerUsuarioAuditoria(user);

        Assert.Null(resultado);
    }

    [Theory]
    [InlineData("user")]
    [InlineData("anon")]
    [InlineData("anonymous")]
    [InlineData("system")]
    [InlineData("unknown")]
    public void ObtenerUsuarioAuditoria_ConPlaceholdersRechazados_DeberiaRetornarNull(string placeholder)
    {
        var claims = new[] { new Claim("name", placeholder) };
        var identity = new ClaimsIdentity(claims, "Test");
        var user = new ClaimsPrincipal(identity);

        var resultado = _servicio.ObtenerUsuarioAuditoria(user);

        Assert.Null(resultado);
    }

    [Fact]
    public void ObtenerUsuarioAuditoria_ConGivenNameYFamilyName_DeberiaRetornarNombreCompleto()
    {
        var claims = new[]
        {
            new Claim("given_name", "Carlos"),
            new Claim("family_name", "Rodriguez")
        };
        var identity = new ClaimsIdentity(claims, "Test");
        var user = new ClaimsPrincipal(identity);

        var resultado = _servicio.ObtenerUsuarioAuditoria(user);

        Assert.Equal("Carlos Rodriguez", resultado);
    }

    [Fact]
    public void ObtenerUsuarioAuditoria_ConPreferredUsername_DeberiaRetornarValor()
    {
        var claims = new[] { new Claim("preferred_username", "jperez@empresa.com") };
        var identity = new ClaimsIdentity(claims, "Test");
        var user = new ClaimsPrincipal(identity);

        var resultado = _servicio.ObtenerUsuarioAuditoria(user);

        Assert.Equal("jperez@empresa.com", resultado);
    }

    [Fact]
    public void ObtenerUsuarioAuditoria_ConSub_DeberiaRetornarValor()
    {
        var claims = new[] { new Claim("sub", "auth0|123456789") };
        var identity = new ClaimsIdentity(claims, "Test");
        var user = new ClaimsPrincipal(identity);

        var resultado = _servicio.ObtenerUsuarioAuditoria(user);

        Assert.Equal("auth0|123456789", resultado);
    }

    [Fact]
    public void ObtenerUsuarioAuditoria_PriorizaNameSobreEmail()
    {
        var claims = new[]
        {
            new Claim("name", "Ana Lopez"),
            new Claim(ClaimTypes.Email, "ana@empresa.com")
        };
        var identity = new ClaimsIdentity(claims, "Test");
        var user = new ClaimsPrincipal(identity);

        var resultado = _servicio.ObtenerUsuarioAuditoria(user);

        Assert.Equal("Ana Lopez", resultado);
    }

    [Fact]
    public void ObtenerUsuarioAuditoria_ConUserSinClaimsValidos_DeberiaRetornarNull()
    {
        var identity = new ClaimsIdentity();
        var user = new ClaimsPrincipal(identity);

        var resultado = _servicio.ObtenerUsuarioAuditoria(user);

        Assert.Null(resultado);
    }
}
