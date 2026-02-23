using System.Text.Json;
using SaludSa.Compartido.Utilities;

namespace SaludSa.Compartido.PruebasUnitarias.Utilities;

/// <summary>
/// Pruebas unitarias para <see cref="AffinityErrorHelper"/>.
/// </summary>
public class AffinityErrorHelperPruebasUnitarias
{
    #region ObtenerMensajeErrorAffinity - null y vacío

    [Fact]
    public void ObtenerMensajeErrorAffinity_ConContenidoNull_DeberiaRetornarMensajePorDefecto()
    {
        var resultado = AffinityErrorHelper.ObtenerMensajeErrorAffinity(null);

        Assert.Equal("Error", resultado);
    }

    [Fact]
    public void ObtenerMensajeErrorAffinity_ConContenidoNullYMensajePorDefecto_DeberiaRetornarMensajePorDefecto()
    {
        var resultado = AffinityErrorHelper.ObtenerMensajeErrorAffinity(null, "Fallback");

        Assert.Equal("Fallback", resultado);
    }

    [Fact]
    public void ObtenerMensajeErrorAffinity_ConContenidoVacio_DeberiaRetornarMensajePorDefecto()
    {
        var resultado = AffinityErrorHelper.ObtenerMensajeErrorAffinity("   ", "Custom");

        Assert.Equal("Custom", resultado);
    }

    #endregion

    #region ObtenerMensajeErrorAffinity - JSON Affinity

    [Fact]
    public void ObtenerMensajeErrorAffinity_ConJsonConteniendoErrors_DeberiaRetornarJsonCompleto()
    {
        const string json = "{\"errors\":[{\"message\":\"Invalid\"}]}";

        var resultado = AffinityErrorHelper.ObtenerMensajeErrorAffinity(json);

        Assert.Equal(json, resultado);
    }

    [Fact]
    public void ObtenerMensajeErrorAffinity_ConJsonConteniendoError_DeberiaRetornarJsonCompleto()
    {
        const string json = "{\"error\":\"not_found\"}";

        var resultado = AffinityErrorHelper.ObtenerMensajeErrorAffinity(json);

        Assert.Equal(json, resultado);
    }

    #endregion

    #region ObtenerMensajeErrorAffinity - message

    [Fact]
    public void ObtenerMensajeErrorAffinity_ConJsonConPropiedadMessage_DeberiaRetornarMensaje()
    {
        const string json = "{\"message\":\"El recurso no existe\"}";

        var resultado = AffinityErrorHelper.ObtenerMensajeErrorAffinity(json);

        Assert.Equal("El recurso no existe", resultado);
    }

    #endregion

    #region ObtenerMensajeErrorAffinity - no JSON

    [Fact]
    public void ObtenerMensajeErrorAffinity_ConTextoPlano_DeberiaRetornarTextoPlano()
    {
        const string texto = "Error de red: connection refused";

        var resultado = AffinityErrorHelper.ObtenerMensajeErrorAffinity(texto);

        Assert.Equal(texto, resultado);
    }

    #endregion

    #region EsJsonErrorAffinity

    [Fact]
    public void EsJsonErrorAffinity_ConContenidoNull_DeberiaRetornarFalse()
    {
        var resultado = AffinityErrorHelper.EsJsonErrorAffinity(null);

        Assert.False(resultado);
    }

    [Fact]
    public void EsJsonErrorAffinity_ConContenidoVacio_DeberiaRetornarFalse()
    {
        var resultado = AffinityErrorHelper.EsJsonErrorAffinity("  ");

        Assert.False(resultado);
    }

    [Fact]
    public void EsJsonErrorAffinity_ConJsonConErrors_DeberiaRetornarTrue()
    {
        const string json = "{\"errors\":[]}";

        var resultado = AffinityErrorHelper.EsJsonErrorAffinity(json);

        Assert.True(resultado);
    }

    [Fact]
    public void EsJsonErrorAffinity_ConJsonConError_DeberiaRetornarTrue()
    {
        const string json = "{\"error\":\"bad_request\"}";

        var resultado = AffinityErrorHelper.EsJsonErrorAffinity(json);

        Assert.True(resultado);
    }

    [Fact]
    public void EsJsonErrorAffinity_ConJsonSinErrorsNiError_DeberiaRetornarFalse()
    {
        const string json = "{\"data\":\"value\"}";

        var resultado = AffinityErrorHelper.EsJsonErrorAffinity(json);

        Assert.False(resultado);
    }

    [Fact]
    public void EsJsonErrorAffinity_ConTextoQueNoEsJson_DeberiaRetornarFalse()
    {
        var resultado = AffinityErrorHelper.EsJsonErrorAffinity("not json");

        Assert.False(resultado);
    }

    #endregion
}
