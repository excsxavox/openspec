using SaludSa.Compartido.Infraestructura.Autorizacion;

namespace SaludSa.Autenticacion.Core.PruebasUnitarias.Infraestructura.Autorizacion;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioNormalizacionRutas"/>.
/// Cubre la normalización de rutas API incluyendo GUIDs, undefined, null y enteros.
/// </summary>
public class ServicioNormalizacionRutasPruebasUnitarias
{
    private readonly ServicioNormalizacionRutas _servicio = new();

    [Fact]
    public void NormalizarRuta_ConGuid_DeberiaReemplazarPorId()
    {
        var ruta = "/api/ventas/v1/digitalizacion/ventas/550e8400-e29b-41d4-a716-446655440000/documentos";
        var resultado = _servicio.NormalizarRuta(ruta, "GET");

        Assert.Equal("/api/ventas/v1/digitalizacion/ventas/{id}/documentos", resultado);
    }

    [Fact]
    public void NormalizarRuta_ConUndefined_DeberiaReemplazarPorId()
    {
        var ruta = "/api/ventas/v1/digitalizacion/ventas/undefined/documentos";
        var resultado = _servicio.NormalizarRuta(ruta, "GET");

        Assert.Equal("/api/ventas/v1/digitalizacion/ventas/{id}/documentos", resultado);
    }

    [Fact]
    public void NormalizarRuta_ConNull_DeberiaReemplazarPorId()
    {
        var ruta = "/api/ventas/v1/digitalizacion/ventas/null/documentos";
        var resultado = _servicio.NormalizarRuta(ruta, "GET");

        Assert.Equal("/api/ventas/v1/digitalizacion/ventas/{id}/documentos", resultado);
    }

    [Fact]
    public void NormalizarRuta_ConUndefinedMayusculas_DeberiaReemplazarPorId()
    {
        var ruta = "/api/ventas/v1/digitalizacion/ventas/UNDEFINED/documentos";
        var resultado = _servicio.NormalizarRuta(ruta, "GET");

        Assert.Equal("/api/ventas/v1/digitalizacion/ventas/{id}/documentos", resultado);
    }

    [Fact]
    public void NormalizarRuta_ConQueryString_DeberiaRemoverQuery()
    {
        var ruta = "/api/ventas/v1/digitalizacion/buscar?pagina=1&tamano=10";
        var resultado = _servicio.NormalizarRuta(ruta, "GET");

        Assert.Equal("/api/ventas/v1/digitalizacion/buscar", resultado);
    }

    [Fact]
    public void NormalizarRuta_ConTrailingSlash_DeberiaRemoverlo()
    {
        var ruta = "/api/ventas/v1/digitalizacion/buscar/";
        var resultado = _servicio.NormalizarRuta(ruta, "GET");

        Assert.Equal("/api/ventas/v1/digitalizacion/buscar", resultado);
    }

    [Fact]
    public void NormalizarRuta_ConParametroIdEnRuta_DeberiaNormalizarAId()
    {
        var ruta = "/api/lugares/v1/compania/123e4567-e89b-12d3-a456-426614174000";
        var resultado = _servicio.NormalizarRuta(ruta, "GET");

        Assert.Equal("/api/lugares/v1/compania/{id}", resultado);
    }

    [Fact]
    public void NormalizarRuta_RutaVacia_DeberiaDevolverVacio()
    {
        var resultado = _servicio.NormalizarRuta("", "GET");
        Assert.Equal("", resultado);
    }

    [Fact]
    public void NormalizarRuta_RutaNula_DeberiaDevolverVacio()
    {
        var resultado = _servicio.NormalizarRuta(null!, "GET");
        Assert.Equal("", resultado);
    }
}
