using SaludSa.Compartido.Aplicacion.Contratos;

namespace SaludSa.Compartido.PruebasUnitarias.Aplicacion.Contratos;

/// <summary>
/// Pruebas unitarias para <see cref="RespuestaApi"/>, <see cref="RespuestaApi{T}"/> y <see cref="ResultadoOperacion"/>.
/// </summary>
public class RespuestaApiPruebasUnitarias
{
    #region RespuestaApi - Exito

    [Fact]
    public void RespuestaApi_Exito_DeberiaRetornarRespuestaConCodigo200()
    {
        var resultado = RespuestaApi.Exito();

        Assert.NotNull(resultado);
        Assert.Equal(200, resultado.Resultado.Codigo);
        Assert.Equal("Operación exitosa", resultado.Resultado.Mensaje);
        Assert.Null(resultado.Data);
    }

    [Fact]
    public void RespuestaApi_ExitoConMensaje_DeberiaUsarMensajePersonalizado()
    {
        const string mensaje = "Recurso creado";
        var resultado = RespuestaApi.Exito(mensaje);

        Assert.Equal(mensaje, resultado.Resultado.Mensaje);
    }

    #endregion

    #region RespuestaApi - Error

    [Fact]
    public void RespuestaApi_ErrorConListaDetalle_DeberiaRetornarRespuestaConDetalles()
    {
        var detalle = new List<string> { "Error 1", "Error 2" };
        var resultado = RespuestaApi.Error(400, "Validación fallida", detalle);

        Assert.Equal(400, resultado.Resultado.Codigo);
        Assert.Equal("Validación fallida", resultado.Resultado.Mensaje);
        Assert.Equal(2, resultado.Resultado.Detalle.Count);
        Assert.Contains("Error 1", resultado.Resultado.Detalle);
        Assert.Contains("Error 2", resultado.Resultado.Detalle);
    }

    [Fact]
    public void RespuestaApi_ErrorConDetalleUnico_DeberiaCrearListaConUnElemento()
    {
        var resultado = RespuestaApi.Error(404, "No encontrado", "El recurso no existe");

        Assert.Equal(404, resultado.Resultado.Codigo);
        Assert.Single(resultado.Resultado.Detalle);
        Assert.Equal("El recurso no existe", resultado.Resultado.Detalle[0]);
    }

    [Fact]
    public void RespuestaApi_ErrorConDetalleNull_DeberiaUsarListaVacia()
    {
        var resultado = RespuestaApi.Error(500, "Error", (List<string>?)null);

        Assert.NotNull(resultado.Resultado.Detalle);
        Assert.Empty(resultado.Resultado.Detalle);
    }

    #endregion

    #region RespuestaApi<T> - Exito

    [Fact]
    public void RespuestaApiT_Exito_DeberiaRetornarRespuestaConData()
    {
        var datos = new { Id = 1, Nombre = "Test" };
        var resultado = RespuestaApi<object>.Exito(datos);

        Assert.NotNull(resultado);
        Assert.Equal(200, resultado.Resultado.Codigo);
        Assert.Equal(datos, resultado.Data);
    }

    [Fact]
    public void RespuestaApiT_ExitoConMensaje_DeberiaUsarMensajePersonalizado()
    {
        var resultado = RespuestaApi<int>.Exito(42, "Valor obtenido");

        Assert.Equal("Valor obtenido", resultado.Resultado.Mensaje);
        Assert.Equal(42, resultado.Data);
    }

    #endregion

    #region RespuestaApi<T> - Error

    [Fact]
    public void RespuestaApiT_ErrorConLista_DeberiaRetornarDataDefault()
    {
        var resultado = RespuestaApi<string>.Error(400, "Error", new List<string> { "Detalle" });

        Assert.Equal(400, resultado.Resultado.Codigo);
        Assert.Null(resultado.Data);
    }

    [Fact]
    public void RespuestaApiT_ErrorConDetalleUnico_DeberiaCrearListaConUnElemento()
    {
        var resultado = RespuestaApi<int>.Error(404, "No encontrado", "Id no existe");

        Assert.Single(resultado.Resultado.Detalle);
        Assert.Equal(0, resultado.Data);
    }

    #endregion

    #region Constructores

    [Fact]
    public void RespuestaApi_ConstructorPorDefecto_DeberiaInicializarResultado()
    {
        var respuesta = new RespuestaApi();

        Assert.NotNull(respuesta.Resultado);
        Assert.Equal(200, respuesta.Resultado.Codigo);
        Assert.Equal("Operación exitosa", respuesta.Resultado.Mensaje);
        Assert.NotNull(respuesta.Resultado.Detalle);
    }

    [Fact]
    public void RespuestaApiT_ConstructorConParametros_DeberiaAsignarDataYResultado()
    {
        var datos = new List<int> { 1, 2, 3 };
        var respuesta = new RespuestaApi<List<int>>(datos, 200, "OK", null);

        Assert.Equal(datos, respuesta.Data);
        Assert.Equal(200, respuesta.Resultado.Codigo);
        Assert.Equal("OK", respuesta.Resultado.Mensaje);
        Assert.NotNull(respuesta.Resultado.Detalle);
        Assert.Empty(respuesta.Resultado.Detalle);
    }

    [Fact]
    public void ResultadoOperacion_ValoresPorDefecto_DeberiaTenerCodigoCeroYMensajeVacio()
    {
        var resultado = new ResultadoOperacion();

        Assert.Equal(0, resultado.Codigo);
        Assert.Equal(string.Empty, resultado.Mensaje);
        Assert.NotNull(resultado.Detalle);
        Assert.Empty(resultado.Detalle);
    }

    [Fact]
    public void RespuestaApi_ErrorConDescripcion_DeberiaAsignarDescripcionEnResultado()
    {
        var detalle = new List<string> { "TraceId: abc" };
        var descripcion = "Excepción: valor inválido";

        var resultado = RespuestaApi.Error(500, "Error interno", detalle, descripcion);

        Assert.Equal(500, resultado.Resultado.Codigo);
        Assert.Equal("Error interno", resultado.Resultado.Mensaje);
        Assert.Equal(descripcion, resultado.Resultado.Descripcion);
        Assert.Single(resultado.Resultado.Detalle);
        Assert.Equal("TraceId: abc", resultado.Resultado.Detalle[0]);
    }

    [Fact]
    public void RespuestaApi_ErrorConDescripcionNull_DeberiaDejarDescripcionNull()
    {
        var resultado = RespuestaApi.Error(400, "Bad request", (List<string>?)null, null);

        Assert.Null(resultado.Resultado.Descripcion);
    }

    [Fact]
    public void RespuestaApiT_ConstructorPorDefecto_DeberiaInicializarResultadoYDataNull()
    {
        var respuesta = new RespuestaApi<string>();

        Assert.Null(respuesta.Data);
        Assert.NotNull(respuesta.Resultado);
        Assert.Equal(0, respuesta.Resultado.Codigo);
        Assert.Equal(string.Empty, respuesta.Resultado.Mensaje);
    }

    #endregion
}
