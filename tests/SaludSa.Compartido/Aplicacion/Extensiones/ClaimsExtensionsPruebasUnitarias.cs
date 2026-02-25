using System.Security.Claims;
using SaludSa.Compartido.Aplicacion.Extensiones;

namespace SaludSa.Compartido.PruebasUnitarias.Aplicacion.Extensiones;

/// <summary>
/// Pruebas unitarias para <see cref="ClaimsExtensions"/>.
/// </summary>
public class ClaimsExtensionsPruebasUnitarias
{
    #region ObtenerIdUsuarioOpcional

    [Fact]
    public void ObtenerIdUsuarioOpcional_ConUserNull_DeberiaRetornarNull()
    {
        ClaimsPrincipal? user = null;

        var resultado = user.ObtenerIdUsuarioOpcional();

        Assert.Null(resultado);
    }

    [Fact]
    public void ObtenerIdUsuarioOpcional_ConClaimSubValido_DeberiaRetornarGuid()
    {
        var id = Guid.NewGuid();
        var user = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("sub", id.ToString()) }));

        var resultado = user.ObtenerIdUsuarioOpcional();

        Assert.Equal(id, resultado);
    }

    [Fact]
    public void ObtenerIdUsuarioOpcional_ConNameIdentifierCuandoNoSub_DeberiaRetornarGuid()
    {
        var id = Guid.NewGuid();
        var user = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, id.ToString()) }));

        var resultado = user.ObtenerIdUsuarioOpcional();

        Assert.Equal(id, resultado);
    }

    [Fact]
    public void ObtenerIdUsuarioOpcional_ConValorNoGuid_DeberiaRetornarNull()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("sub", "no-es-guid") }));

        var resultado = user.ObtenerIdUsuarioOpcional();

        Assert.Null(resultado);
    }

    [Fact]
    public void ObtenerIdUsuarioOpcional_SinClaimsDeId_DeberiaRetornarNull()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("email", "a@b.com") }));

        var resultado = user.ObtenerIdUsuarioOpcional();

        Assert.Null(resultado);
    }

    #endregion

    #region ObtenerIdUsuario

    [Fact]
    public void ObtenerIdUsuario_ConClaimSubValido_DeberiaRetornarGuid()
    {
        var id = Guid.NewGuid();
        var user = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("sub", id.ToString()) }));

        var resultado = user.ObtenerIdUsuario();

        Assert.Equal(id, resultado);
    }

    [Fact]
    public void ObtenerIdUsuario_SinClaimDeId_DeberiaLanzarUnauthorizedAccessException()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(Array.Empty<Claim>()));

        var ex = Assert.Throws<UnauthorizedAccessException>(() => user.ObtenerIdUsuario());

        Assert.Contains("ID de usuario", ex.Message);
    }

    [Fact]
    public void ObtenerIdUsuario_ConValorNoGuid_DeberiaLanzarUnauthorizedAccessException()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("sub", "invalido") }));

        var ex = Assert.Throws<UnauthorizedAccessException>(() => user.ObtenerIdUsuario());

        Assert.Contains("no es válido", ex.Message);
    }

    #endregion

    #region ObtenerCorreo

    [Fact]
    public void ObtenerCorreo_ConClaimEmail_DeberiaRetornarCorreo()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("email", "u@test.com") }));

        var resultado = user.ObtenerCorreo();

        Assert.Equal("u@test.com", resultado);
    }

    [Fact]
    public void ObtenerCorreo_SinClaimCorreo_DeberiaLanzarUnauthorizedAccessException()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(Array.Empty<Claim>()));

        var ex = Assert.Throws<UnauthorizedAccessException>(() => user.ObtenerCorreo());

        Assert.Contains("correo", ex.Message);
    }

    #endregion

    #region ObtenerIdCompania / ObtenerIdTenant

    [Fact]
    public void ObtenerIdCompania_ConClaimIdCompania_DeberiaRetornarGuid()
    {
        var id = Guid.NewGuid();
        var user = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("id_compania", id.ToString()) }));

        var resultado = user.ObtenerIdCompania();

        Assert.Equal(id, resultado);
    }

    [Fact]
    public void ObtenerIdCompania_SinClaim_DeberiaRetornarNull()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(Array.Empty<Claim>()));

        var resultado = user.ObtenerIdCompania();

        Assert.Null(resultado);
    }

    [Fact]
    public void ObtenerIdTenant_DeberiaRetornarMismoValorQueObtenerIdCompania()
    {
        var id = Guid.NewGuid();
        var user = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("id_compania", id.ToString()) }));

        Assert.Equal(user.ObtenerIdCompania(), user.ObtenerIdTenant());
    }

    #endregion

    #region ObtenerNombreCompleto

    [Fact]
    public void ObtenerNombreCompleto_ConClaimName_DeberiaRetornarNombre()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("name", "Juan Pérez") }));

        var resultado = user.ObtenerNombreCompleto();

        Assert.Equal("Juan Pérez", resultado);
    }

    [Fact]
    public void ObtenerNombreCompleto_SinClaim_DeberiaRetornarVacio()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(Array.Empty<Claim>()));

        var resultado = user.ObtenerNombreCompleto();

        Assert.Empty(resultado);
    }

    #endregion

    #region ObtenerTipoUsuario

    [Fact]
    public void ObtenerTipoUsuario_ConClaimTipoUsuario_DeberiaRetornarValor()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("tipo_usuario", "INTERNO") }));

        var resultado = user.ObtenerTipoUsuario();

        Assert.Equal("INTERNO", resultado);
    }

    [Fact]
    public void ObtenerTipoUsuario_SinClaim_DeberiaRetornarNull()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(Array.Empty<Claim>()));

        var resultado = user.ObtenerTipoUsuario();

        Assert.Null(resultado);
    }

    #endregion

    #region ObtenerIdSesion

    [Fact]
    public void ObtenerIdSesion_ConClaimValido_DeberiaRetornarGuid()
    {
        var id = Guid.NewGuid();
        var user = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("id_sesion", id.ToString()) }));

        var resultado = user.ObtenerIdSesion();

        Assert.Equal(id, resultado);
    }

    [Fact]
    public void ObtenerIdSesion_SinClaim_DeberiaRetornarNull()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(Array.Empty<Claim>()));

        var resultado = user.ObtenerIdSesion();

        Assert.Null(resultado);
    }

    #endregion

    #region ObtenerIdAffinity

    [Fact]
    public void ObtenerIdAffinity_ConClaimValido_DeberiaRetornarLong()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("id_affinity", "12345") }));

        var resultado = user.ObtenerIdAffinity();

        Assert.Equal(12345L, resultado);
    }

    [Fact]
    public void ObtenerIdAffinity_SinClaim_DeberiaRetornarNull()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(Array.Empty<Claim>()));

        var resultado = user.ObtenerIdAffinity();

        Assert.Null(resultado);
    }

    #endregion

    #region EstaAutenticado

    [Fact]
    public void EstaAutenticado_ConIdUsuarioValido_DeberiaRetornarTrue()
    {
        var id = Guid.NewGuid();
        var user = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("sub", id.ToString()) }));

        var resultado = user.EstaAutenticado();

        Assert.True(resultado);
    }

    [Fact]
    public void EstaAutenticado_SinIdUsuario_DeberiaRetornarFalse()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(Array.Empty<Claim>()));

        var resultado = user.EstaAutenticado();

        Assert.False(resultado);
    }

    #endregion
}
