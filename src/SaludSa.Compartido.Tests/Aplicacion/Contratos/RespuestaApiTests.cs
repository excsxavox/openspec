using SaludSa.Compartido.Aplicacion.Contratos;
using Xunit;

namespace SaludSa.Compartido.Tests.Aplicacion.Contratos;

/// <summary>
/// Pruebas unitarias para <see cref="RespuestaApi{T}"/> y <see cref="RespuestaApi"/>.
/// </summary>
public class RespuestaApiTests
{
    [Fact]
    public void Constructor_Generico_ResultadoPorDefecto()
    {
        var r = new RespuestaApi<string>();
        Assert.Null(r.Data);
        Assert.NotNull(r.Resultado);
        Assert.Equal(0, r.Resultado.Codigo);
    }

    [Fact]
    public void Constructor_GenericoConParametros_AsignaDataYResultado()
    {
        var r = new RespuestaApi<int>(42, 200, "OK", new List<string> { "detalle" });
        Assert.Equal(42, r.Data);
        Assert.Equal(200, r.Resultado.Codigo);
        Assert.Equal("OK", r.Resultado.Mensaje);
        Assert.Single(r.Resultado.Detalle);
        Assert.Equal("detalle", r.Resultado.Detalle[0]);
    }

    [Fact]
    public void Exito_Generico_DevuelveRespuestaConDataYCodigo200()
    {
        var r = RespuestaApi<string>.Exito("dato", "Éxito");
        Assert.Equal("dato", r.Data);
        Assert.Equal(200, r.Resultado.Codigo);
        Assert.Equal("Éxito", r.Resultado.Mensaje);
    }

    [Fact]
    public void Error_GenericoConLista_DevuelveRespuestaSinData()
    {
        var r = RespuestaApi<int>.Error(400, "Bad Request", new List<string> { "d1", "d2" });
        Assert.Equal(0, r.Data);
        Assert.Equal(400, r.Resultado.Codigo);
        Assert.Equal(2, r.Resultado.Detalle.Count);
    }

    [Fact]
    public void Error_GenericoConUnDetalle_DevuelveRespuestaConUnDetalle()
    {
        var r = RespuestaApi<bool>.Error(404, "No encontrado", "Recurso inexistente");
        Assert.Equal(404, r.Resultado.Codigo);
        Assert.Single(r.Resultado.Detalle);
        Assert.Equal("Recurso inexistente", r.Resultado.Detalle[0]);
    }

    [Fact]
    public void RespuestaApi_SinDatos_Exito_DevuelveCodigo200()
    {
        var r = RespuestaApi.Exito("OK");
        Assert.Null(r.Data);
        Assert.Equal(200, r.Resultado.Codigo);
    }

    [Fact]
    public void RespuestaApi_SinDatos_Error_DevuelveCodigoYMensaje()
    {
        var r = RespuestaApi.Error(500, "Error interno", "Detalle");
        Assert.Equal(500, r.Resultado.Codigo);
        Assert.Single(r.Resultado.Detalle);
    }

    [Fact]
    public void RespuestaApi_SinDatos_Error_ConDescripcion_AsignaDescripcionEnResultado()
    {
        var r = RespuestaApi.Error(500, "Error interno", new List<string> { "d1" }, "Descripción técnica");
        Assert.Equal(500, r.Resultado.Codigo);
        Assert.Equal("Descripción técnica", r.Resultado.Descripcion);
        Assert.Single(r.Resultado.Detalle);
    }
}
