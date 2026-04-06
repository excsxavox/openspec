using Microsoft.AspNetCore.Http;
using SaludSa.Catalogos.Infraestructura.Adaptadores;

namespace SaludSa.Catalogos.Infraestructura.PruebasUnitarias.Adaptadores;

public class ProveedorIdTracePruebasUnitarias
{
    [Fact]
    public void ObtenerIdTrace_SinHttpContext_DeberiaRetornarCadenaVacia()
    {
        var accessor = new HttpContextAccessor();
        var proveedor = new ProveedorIdTrace(accessor);

        Assert.Equal(string.Empty, proveedor.ObtenerIdTrace());
    }

    [Fact]
    public void ObtenerRutaActual_SinHttpContext_DeberiaRetornarCadenaVacia()
    {
        var accessor = new HttpContextAccessor();
        var proveedor = new ProveedorIdTrace(accessor);

        Assert.Equal(string.Empty, proveedor.ObtenerRutaActual());
    }

    [Fact]
    public void ObtenerIdTrace_YRuta_ConContexto_DeberiaLeerValores()
    {
        var contexto = new DefaultHttpContext();
        contexto.TraceIdentifier = "trace-abc";
        contexto.Request.Path = "/api/v1/catalogos/planes";
        var accessor = new HttpContextAccessor { HttpContext = contexto };
        var proveedor = new ProveedorIdTrace(accessor);

        Assert.Equal("trace-abc", proveedor.ObtenerIdTrace());
        Assert.Equal("/api/v1/catalogos/planes", proveedor.ObtenerRutaActual());
    }
}
