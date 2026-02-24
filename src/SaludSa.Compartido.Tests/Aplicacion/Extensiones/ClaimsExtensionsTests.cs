using System.Security.Claims;
using SaludSa.Compartido.Aplicacion.Extensiones;
using Xunit;

namespace SaludSa.Compartido.Tests.Aplicacion.Extensiones;

/// <summary>
/// Pruebas unitarias para <see cref="ClaimsExtensions"/>.
/// </summary>
public class ClaimsExtensionsTests
{
    private static ClaimsPrincipal CrearUsuario(params (string Type, string Value)[] claims)
    {
        var identity = new ClaimsIdentity(
            claims.Select(c => new Claim(c.Type, c.Value)),
            "Test");
        return new ClaimsPrincipal(identity);
    }

    [Fact]
    public void ObtenerIdUsuarioOpcional_UserNull_DevuelveNull()
    {
        var resultado = ClaimsExtensions.ObtenerIdUsuarioOpcional(null);
        Assert.Null(resultado);
    }

    [Fact]
    public void ObtenerIdUsuarioOpcional_SinClaimSub_DevuelveNull()
    {
        var user = CrearUsuario(("email", "a@b.com"));
        var resultado = user.ObtenerIdUsuarioOpcional();
        Assert.Null(resultado);
    }

    [Fact]
    public void ObtenerIdUsuarioOpcional_ConSubValido_DevuelveGuid()
    {
        var id = Guid.NewGuid();
        var user = CrearUsuario(("sub", id.ToString()));
        var resultado = user.ObtenerIdUsuarioOpcional();
        Assert.Equal(id, resultado);
    }

    [Fact]
    public void ObtenerIdUsuarioOpcional_ConNameIdentifier_DevuelveGuid()
    {
        var id = Guid.NewGuid();
        var user = CrearUsuario((ClaimTypes.NameIdentifier, id.ToString()));
        var resultado = user.ObtenerIdUsuarioOpcional();
        Assert.Equal(id, resultado);
    }

    [Fact]
    public void ObtenerIdUsuario_SinClaimId_LanzaUnauthorizedAccessException()
    {
        var user = CrearUsuario(("email", "a@b.com"));
        var ex = Assert.Throws<UnauthorizedAccessException>(() => user.ObtenerIdUsuario());
        Assert.Contains("ID de usuario", ex.Message);
    }

    [Fact]
    public void ObtenerIdUsuario_ConSubValido_DevuelveGuid()
    {
        var id = Guid.NewGuid();
        var user = CrearUsuario(("sub", id.ToString()));
        var resultado = user.ObtenerIdUsuario();
        Assert.Equal(id, resultado);
    }

    [Fact]
    public void ObtenerCorreo_SinClaim_LanzaUnauthorizedAccessException()
    {
        var user = CrearUsuario(("sub", Guid.NewGuid().ToString()));
        var ex = Assert.Throws<UnauthorizedAccessException>(() => user.ObtenerCorreo());
        Assert.Contains("correo", ex.Message);
    }

    [Fact]
    public void ObtenerCorreo_ConEmail_DevuelveValor()
    {
        var user = CrearUsuario(("sub", Guid.NewGuid().ToString()), ("email", "u@test.com"));
        Assert.Equal("u@test.com", user.ObtenerCorreo());
    }

    [Fact]
    public void ObtenerIdCompania_SinClaim_DevuelveNull()
    {
        var user = CrearUsuario(("sub", Guid.NewGuid().ToString()));
        var resultado = user.ObtenerIdCompania();
        Assert.Null(resultado);
    }

    [Fact]
    public void ObtenerIdCompania_ConClaim_DevuelveGuid()
    {
        var id = Guid.NewGuid();
        var user = CrearUsuario(("id_compania", id.ToString()));
        var resultado = user.ObtenerIdCompania();
        Assert.Equal(id, resultado);
    }

    [Fact]
    public void ObtenerIdTenant_DevuelveMismoQueObtenerIdCompania()
    {
        var id = Guid.NewGuid();
        var user = CrearUsuario(("id_compania", id.ToString()));
        Assert.Equal(user.ObtenerIdCompania(), user.ObtenerIdTenant());
    }

    [Fact]
    public void ObtenerNombreCompleto_SinClaim_DevuelveVacio()
    {
        var user = CrearUsuario(("sub", Guid.NewGuid().ToString()));
        var resultado = user.ObtenerNombreCompleto();
        Assert.Equal(string.Empty, resultado);
    }

    [Fact]
    public void ObtenerNombreCompleto_ConName_DevuelveValor()
    {
        var user = CrearUsuario(("name", "Juan Pérez"));
        Assert.Equal("Juan Pérez", user.ObtenerNombreCompleto());
    }

    [Fact]
    public void ObtenerTipoUsuario_SinClaim_DevuelveNull()
    {
        var user = CrearUsuario(("sub", Guid.NewGuid().ToString()));
        Assert.Null(user.ObtenerTipoUsuario());
    }

    [Fact]
    public void ObtenerTipoUsuario_ConClaim_DevuelveValor()
    {
        var user = CrearUsuario(("tipo_usuario", "INTERNO"));
        Assert.Equal("INTERNO", user.ObtenerTipoUsuario());
    }

    [Fact]
    public void ObtenerIdSesion_ConGuidValido_DevuelveGuid()
    {
        var id = Guid.NewGuid();
        var user = CrearUsuario(("id_sesion", id.ToString()));
        Assert.Equal(id, user.ObtenerIdSesion());
    }

    [Fact]
    public void ObtenerIdAffinity_ConClaim_DevuelveLong()
    {
        var user = CrearUsuario(("id_affinity", "12345"));
        Assert.Equal(12345L, user.ObtenerIdAffinity());
    }

    [Fact]
    public void EstaAutenticado_ConSubValido_DevuelveTrue()
    {
        var user = CrearUsuario(("sub", Guid.NewGuid().ToString()));
        Assert.True(user.EstaAutenticado());
    }

    [Fact]
    public void EstaAutenticado_SinSub_DevuelveFalse()
    {
        var user = CrearUsuario(("email", "a@b.com"));
        Assert.False(user.EstaAutenticado());
    }
}
