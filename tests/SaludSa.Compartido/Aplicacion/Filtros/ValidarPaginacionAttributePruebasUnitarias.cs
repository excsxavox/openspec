using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Filtros;

namespace SaludSa.Compartido.PruebasUnitarias.Aplicacion.Filtros;

/// <summary>
/// Pruebas unitarias para <see cref="ValidarPaginacionAttribute"/>.
/// </summary>
public class ValidarPaginacionAttributePruebasUnitarias
{
    private static ActionExecutingContext CrearContexto(string? pagina = null, string? tamanoPagina = null)
    {
        var httpContext = new DefaultHttpContext();
        if (pagina != null || tamanoPagina != null)
        {
            var query = new List<string>();
            if (pagina != null) query.Add($"pagina={Uri.EscapeDataString(pagina)}");
            if (tamanoPagina != null) query.Add($"tamanoPagina={Uri.EscapeDataString(tamanoPagina)}");
            httpContext.Request.QueryString = new QueryString("?" + string.Join("&", query));
        }

        var actionContext = new ActionContext(
            httpContext,
            new RouteData(),
            new ActionDescriptor(),
            new Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary());

        var actionArguments = new Dictionary<string, object?>();
        var filter = new ValidarPaginacionAttribute();
        var context = new ActionExecutingContext(
            actionContext,
            new List<IFilterMetadata>(),
            actionArguments,
            new object());

        filter.OnActionExecuting(context);
        return context;
    }

    #region Sin parámetros - continuar

    [Fact]
    public void OnActionExecuting_SinPaginaNiTamanoPagina_DeberiaContinuarSinResult()
    {
        var context = CrearContexto(null, null);

        Assert.Null(context.Result);
    }

    #endregion

    #region Parámetros incompletos - BadRequest

    [Fact]
    public void OnActionExecuting_SoloPaginaSinTamanoPagina_DeberiaRetornarBadRequest()
    {
        var context = CrearContexto("1", null);

        var badRequest = Assert.IsType<BadRequestObjectResult>(context.Result);
        var respuesta = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.Equal(400, respuesta.Resultado.Codigo);
        Assert.Contains("enviarse juntos", respuesta.Resultado.Mensaje);
    }

    [Fact]
    public void OnActionExecuting_SoloTamanoPaginaSinPagina_DeberiaRetornarBadRequest()
    {
        var context = CrearContexto(null, "10");

        var badRequest = Assert.IsType<BadRequestObjectResult>(context.Result);
        var respuesta = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.Equal(400, respuesta.Resultado.Codigo);
    }

    #endregion

    #region Parámetros inválidos - BadRequest

    [Fact]
    public void OnActionExecuting_PaginaNoNumerica_DeberiaRetornarBadRequest()
    {
        var context = CrearContexto("abc", "10");

        var badRequest = Assert.IsType<BadRequestObjectResult>(context.Result);
        var respuesta = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.Equal(400, respuesta.Resultado.Codigo);
        Assert.Contains("pagina", respuesta.Resultado.Mensaje);
    }

    [Fact]
    public void OnActionExecuting_TamanoPaginaNoNumerico_DeberiaRetornarBadRequest()
    {
        var context = CrearContexto("1", "xyz");

        var badRequest = Assert.IsType<BadRequestObjectResult>(context.Result);
        var respuesta = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.Equal(400, respuesta.Resultado.Codigo);
        Assert.Equal("Parámetro de paginación inválido", respuesta.Resultado.Mensaje);
        Assert.NotNull(respuesta.Resultado.Detalle);
        var detalleConcatenado = string.Join(" ", respuesta.Resultado.Detalle);
        Assert.Contains("tamanoPagina", detalleConcatenado);
    }

    #endregion

    #region Rangos inválidos - BadRequest

    [Fact]
    public void OnActionExecuting_PaginaMenorAUno_DeberiaRetornarBadRequest()
    {
        var context = CrearContexto("0", "10");

        var badRequest = Assert.IsType<BadRequestObjectResult>(context.Result);
        var respuesta = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.Equal(400, respuesta.Resultado.Codigo);
        Assert.Contains("Parámetros de paginación inválidos", respuesta.Resultado.Mensaje);
        Assert.Contains("pagina", string.Join(" ", respuesta.Resultado.Detalle));
    }

    [Fact]
    public void OnActionExecuting_TamanoPaginaMenorAUno_DeberiaRetornarBadRequest()
    {
        var context = CrearContexto("1", "0");

        var badRequest = Assert.IsType<BadRequestObjectResult>(context.Result);
        var respuesta = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.Equal(400, respuesta.Resultado.Codigo);
        Assert.True(respuesta.Resultado.Detalle.Any(d => d.Contains("tamanoPagina")));
    }

    [Fact]
    public void OnActionExecuting_TamanoPaginaMayorACien_DeberiaRetornarBadRequest()
    {
        var context = CrearContexto("1", "101");

        var badRequest = Assert.IsType<BadRequestObjectResult>(context.Result);
        var respuesta = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.Equal(400, respuesta.Resultado.Codigo);
        Assert.True(respuesta.Resultado.Detalle.Any(d => d.Contains("100")));
    }

    #endregion

    #region Parámetros válidos - continuar

    [Fact]
    public void OnActionExecuting_ConPaginaYTamanoPaginaValidos_DeberiaContinuarSinResult()
    {
        var context = CrearContexto("1", "10");

        Assert.Null(context.Result);
        Assert.Equal(1, context.ActionArguments["pagina"]);
        Assert.Equal(10, context.ActionArguments["tamanoPagina"]);
    }

    [Fact]
    public void OnActionExecuting_ConPaginaMaximaYTamanoMaximo_DeberiaContinuarSinResult()
    {
        var context = CrearContexto("5", "100");

        Assert.Null(context.Result);
        Assert.Equal(5, context.ActionArguments["pagina"]);
        Assert.Equal(100, context.ActionArguments["tamanoPagina"]);
    }

    #endregion
}
