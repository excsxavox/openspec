using SaludSa.Compartido.Utilities;
using Xunit;

namespace SaludSa.Compartido.PruebasUnitarias.Utilities;

/// <summary>
/// Pruebas unitarias para <see cref="AffinityErrorHelper"/>.
/// </summary>
public class AffinityErrorHelperPruebasUnitarias
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ObtenerMensajeErrorAffinity_ContenidoNuloOVacio_DevuelveMensajePorDefecto(string? contenido)
    {
        var resultado = AffinityErrorHelper.ObtenerMensajeErrorAffinity(contenido, "Error por defecto");
        Assert.Equal("Error por defecto", resultado);
    }

    [Fact]
    public void ObtenerMensajeErrorAffinity_ContenidoVacio_SinMensajePorDefecto_DevuelveError()
    {
        var resultado = AffinityErrorHelper.ObtenerMensajeErrorAffinity("");
        Assert.Equal("Error", resultado);
    }

    [Fact]
    public void ObtenerMensajeErrorAffinity_JsonConErrors_DevuelveContenidoCompleto()
    {
        var json = "{\"errors\":[{\"message\":\"Algo falló\"}]}";
        var resultado = AffinityErrorHelper.ObtenerMensajeErrorAffinity(json, "Default");
        Assert.Equal(json, resultado);
    }

    [Fact]
    public void ObtenerMensajeErrorAffinity_JsonConError_DevuelveContenidoCompleto()
    {
        var json = "{\"error\":\"Unauthorized\"}";
        var resultado = AffinityErrorHelper.ObtenerMensajeErrorAffinity(json, "Default");
        Assert.Equal(json, resultado);
    }

    [Fact]
    public void ObtenerMensajeErrorAffinity_JsonConMessage_DevuelveMensaje()
    {
        var json = "{\"message\":\"Recurso no encontrado\"}";
        var resultado = AffinityErrorHelper.ObtenerMensajeErrorAffinity(json, "Default");
        Assert.Equal("Recurso no encontrado", resultado);
    }

    [Fact]
    public void ObtenerMensajeErrorAffinity_TextoPlanoNoJson_DevuelveTextoPlano()
    {
        var texto = "Internal Server Error";
        var resultado = AffinityErrorHelper.ObtenerMensajeErrorAffinity(texto, "Default");
        Assert.Equal("Internal Server Error", resultado);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("texto sin json", false)]
    [InlineData("{\"data\":1}", false)]
    [InlineData("{\"errors\":[]}", true)]
    [InlineData("{\"error\":\"x\"}", true)]
    public void EsJsonErrorAffinity_VariosContenidos_DevuelveEsperado(string? contenido, bool esperado)
    {
        var resultado = AffinityErrorHelper.EsJsonErrorAffinity(contenido);
        Assert.Equal(esperado, resultado);
    }
}
