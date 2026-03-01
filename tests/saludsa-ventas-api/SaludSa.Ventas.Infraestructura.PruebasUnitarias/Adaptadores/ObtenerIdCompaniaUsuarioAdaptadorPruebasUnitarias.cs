using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Moq;
using SaludSa.Ventas.Infraestructura.Adaptadores;
using Xunit;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Adaptadores;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerIdCompaniaUsuarioAdaptador"/>.
/// </summary>
public class ObtenerIdCompaniaUsuarioAdaptadorPruebasUnitarias
{
    [Fact]
    public void Constructor_ConHttpContextAccessorNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerIdCompaniaUsuarioAdaptador(null!));
        Assert.Equal("httpContextAccessor", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerAsync_CuandoHttpContextEsNull_DeberiaRetornarNull()
    {
        var mockAccessor = new Mock<IHttpContextAccessor>();
        mockAccessor.Setup(x => x.HttpContext).Returns((HttpContext?)null);
        var adaptador = new ObtenerIdCompaniaUsuarioAdaptador(mockAccessor.Object);

        var resultado = await adaptador.ObtenerAsync(CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerAsync_CuandoUserEsNull_DeberiaRetornarNull()
    {
        var context = new DefaultHttpContext();
        var mockAccessor = new Mock<IHttpContextAccessor>();
        mockAccessor.Setup(x => x.HttpContext).Returns(context);
        var adaptador = new ObtenerIdCompaniaUsuarioAdaptador(mockAccessor.Object);

        var resultado = await adaptador.ObtenerAsync(CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerAsync_CuandoUserTieneClaimIdCompania_DeberiaRetornarGuid()
    {
        var idCompania = Guid.NewGuid();
        var identity = new ClaimsIdentity(new[] { new Claim("id_compania", idCompania.ToString()) });
        var user = new ClaimsPrincipal(identity);
        var context = new DefaultHttpContext { User = user };
        var mockAccessor = new Mock<IHttpContextAccessor>();
        mockAccessor.Setup(x => x.HttpContext).Returns(context);
        var adaptador = new ObtenerIdCompaniaUsuarioAdaptador(mockAccessor.Object);

        var resultado = await adaptador.ObtenerAsync(CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal(idCompania, resultado!.Value);
    }

    [Fact]
    public async Task ObtenerAsync_CuandoUserNoTieneClaimIdCompania_DeberiaRetornarNull()
    {
        var identity = new ClaimsIdentity(new[] { new Claim("sub", Guid.NewGuid().ToString()) });
        var user = new ClaimsPrincipal(identity);
        var context = new DefaultHttpContext { User = user };
        var mockAccessor = new Mock<IHttpContextAccessor>();
        mockAccessor.Setup(x => x.HttpContext).Returns(context);
        var adaptador = new ObtenerIdCompaniaUsuarioAdaptador(mockAccessor.Object);

        var resultado = await adaptador.ObtenerAsync(CancellationToken.None);

        Assert.Null(resultado);
    }
}
