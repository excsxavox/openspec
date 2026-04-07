using Microsoft.AspNetCore.Http;
using SaludSa.Catalogos.Infraestructura.Adaptadores;

namespace SaludSa.Catalogos.Infraestructura.PruebasUnitarias.Adaptadores;

public class ProveedorParametrosQueryPruebasUnitarias
{
    [Fact]
    public void ObtenerParametros_SinHttpContext_DeberiaRetornarDiccionarioVacio()
    {
        var accessor = new HttpContextAccessor();
        var proveedor = new ProveedorParametrosQuery(accessor);

        var parametros = proveedor.ObtenerParametros();

        Assert.Empty(parametros);
    }

    [Fact]
    public void ObtenerParametros_ConQueryString_DeberiaCopiarClavesYValores()
    {
        var contexto = new DefaultHttpContext();
        contexto.Request.QueryString = new QueryString("?sponsor_id=9&soloActivos=true");
        var accessor = new HttpContextAccessor { HttpContext = contexto };
        var proveedor = new ProveedorParametrosQuery(accessor);

        var parametros = proveedor.ObtenerParametros();

        Assert.Equal(2, parametros.Count);
        Assert.Equal("9", parametros["sponsor_id"]);
        Assert.Equal("true", parametros["soloActivos"]);
    }
}
