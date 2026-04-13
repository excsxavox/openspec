using SaludSa.ConexionExterna.Core.Aplicacion;

namespace SaludSa.ConexionExterna.Core.PruebasUnitarias.Aplicacion;

/// <summary>
/// Pruebas unitarias para <see cref="ConstruccionLlamadaExterna"/>.
/// </summary>
public class ConstruccionLlamadaExternaPruebasUnitarias
{
    [Theory]
    [InlineData("", "")]
    [InlineData("   ", "")]
    public void NormalizarBaseUrl_CadenaVaciaOSoloEspacios_DevuelveVacia(string entrada, string esperado)
    {
        var resultado = ConstruccionLlamadaExterna.NormalizarBaseUrl(entrada);

        Assert.Equal(esperado, resultado);
    }

    [Fact]
    public void NormalizarBaseUrl_SinBarraFinal_AgregaBarra()
    {
        var resultado = ConstruccionLlamadaExterna.NormalizarBaseUrl("https://api.ejemplo.com");

        Assert.Equal("https://api.ejemplo.com/", resultado);
    }

    [Fact]
    public void NormalizarBaseUrl_ConBarraFinal_MantieneUnaSolaBarra()
    {
        var resultado = ConstruccionLlamadaExterna.NormalizarBaseUrl("https://api.ejemplo.com/");

        Assert.Equal("https://api.ejemplo.com/", resultado);
    }

    [Fact]
    public void NormalizarBaseUrl_RecortaEspaciosAlFinalAntesDeNormalizar()
    {
        var resultado = ConstruccionLlamadaExterna.NormalizarBaseUrl("https://api.ejemplo.com  ");

        Assert.Equal("https://api.ejemplo.com/", resultado);
    }

    [Fact]
    public void CrearRequestGetConBearer_ArmaUrlYEncabezadoAuthorization()
    {
        var req = ConstruccionLlamadaExterna.CrearRequestGetConBearer(
            "https://base.com/api/",
            "ruta/recurso",
            "token-xyz");

        Assert.Equal("GET", req.Metodo);
        Assert.Equal("https://base.com/api/ruta/recurso", req.Url);
        Assert.NotNull(req.Encabezados);
        Assert.Equal("Bearer token-xyz", req.Encabezados["Authorization"]);
        Assert.Equal(30, req.TimeoutSegundos);
    }

    [Fact]
    public void CrearRequestGetConBearer_RutaConBarraInicial_NoDuplicaSlash()
    {
        var req = ConstruccionLlamadaExterna.CrearRequestGetConBearer(
            "https://base.com/api/",
            "/CustomerSupport/x?q=1",
            "t");

        Assert.Equal("https://base.com/api/CustomerSupport/x?q=1", req.Url);
    }

    [Fact]
    public void CrearRequestGetConBearer_EncabezadosAdicionales_SeFusionanYPermitenSobrescribirAuthorization()
    {
        var extra = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Accept", "text/plain" },
            { "Authorization", "Bearer otro" }
        };

        var req = ConstruccionLlamadaExterna.CrearRequestGetConBearer(
            "https://b/",
            "p",
            "primero",
            extra);

        Assert.Equal("Bearer otro", req.Encabezados!["Authorization"]);
        Assert.Equal("text/plain", req.Encabezados["Accept"]);
    }

    [Fact]
    public void CrearRequestGetConBearer_TimeoutPersonalizado_SeAplica()
    {
        var req = ConstruccionLlamadaExterna.CrearRequestGetConBearer(
            "https://b/",
            "p",
            "t",
            timeoutSegundos: 120);

        Assert.Equal(120, req.TimeoutSegundos);
    }

    [Fact]
    public void CrearRequestGetSinBearer_SinEncabezados_DevuelveDiccionarioVacio()
    {
        var req = ConstruccionLlamadaExterna.CrearRequestGetSinBearer("https://b/", "ruta");

        Assert.Equal("GET", req.Metodo);
        Assert.Equal("https://b/ruta", req.Url);
        Assert.NotNull(req.Encabezados);
        Assert.Empty(req.Encabezados);
    }

    [Fact]
    public void CrearRequestGetSinBearer_ConEncabezadosOpcionales_SeCopian()
    {
        var headers = new Dictionary<string, string> { { "Accept", "application/json" } };

        var req = ConstruccionLlamadaExterna.CrearRequestGetSinBearer("https://b/", "r", headers);

        Assert.Equal("application/json", req.Encabezados!["Accept"]);
    }
}
