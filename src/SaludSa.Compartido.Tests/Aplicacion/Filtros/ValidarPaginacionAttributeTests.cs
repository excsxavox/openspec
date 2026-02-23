using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Filtros;
using Xunit;

namespace SaludSa.Compartido.Tests.Aplicacion.Filtros;

/// <summary>
/// Pruebas unitarias para <see cref="ValidarPaginacionAttribute"/>.
/// </summary>
public class ValidarPaginacionAttributeTests
{
    private static ActionExecutingContext CrearContext(string? pagina = null, string? tamanoPagina = null)
    {
        var httpContext = new DefaultHttpContext();
        if (pagina != null || tamanoPagina != null)
        {
            var parts = new List<string>();
            if (!string.IsNullOrEmpty(pagina)) parts.Add($"pagina={Uri.EscapeDataString(pagina)}");
            if (!string.IsNullOrEmpty(tamanoPagina)) parts.Add($"tamanoPagina={Uri.EscapeDataString(tamanoPagina)}");
            httpContext.Request.QueryString = new QueryString("?" + string.Join("&", parts));
        }
        var actionContext = new ActionContext(
            httpContext,
            new RouteData(),
            new ActionDescriptor(),
            new ModelStateDictionary());
        var context = new ActionExecutingContext(
            actionContext,
            new List<IFilterMetadata>(),
            new Dictionary<string, object?>(),
            null!);
        return context;
    }

    [Fact]
    public void OnActionExecuting_SinParametros_NoEstableceResult()
    {
        var context = CrearContext(null, null);
        var filter = new ValidarPaginacionAttribute();
        filter.OnActionExecuting(context);
        Assert.Null(context.Result);
    }

    [Fact]
    public void OnActionExecuting_SoloPagina_DevuelveBadRequest()
    {
        var context = CrearContext("1", null);
        var filter = new ValidarPaginacionAttribute();
        filter.OnActionExecuting(context);
        Assert.NotNull(context.Result);
        var badRequest = Assert.IsType<BadRequestObjectResult>(context.Result);
        var respuesta = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.Equal(400, respuesta.Resultado.Codigo);
        Assert.Contains("juntos", respuesta.Resultado.Mensaje);
    }

    [Fact]
    public void OnActionExecuting_SoloTamanoPagina_DevuelveBadRequest()
    {
        var context = CrearContext(null, "10");
        var filter = new ValidarPaginacionAttribute();
        filter.OnActionExecuting(context);
        var badRequest = Assert.IsType<BadRequestObjectResult>(context.Result);
        var respuesta = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.Equal(400, respuesta.Resultado.Codigo);
    }

    [Fact]
    public void OnActionExecuting_PaginaNoNumerica_DevuelveBadRequest()
    {
        var context = CrearContext("abc", "10");
        var filter = new ValidarPaginacionAttribute();
        filter.OnActionExecuting(context);
        var badRequest = Assert.IsType<BadRequestObjectResult>(context.Result);
        var respuesta = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.Contains("pagina", respuesta.Resultado.Mensaje);
    }

    [Fact]
    public void OnActionExecuting_TamanoPaginaNoNumerico_DevuelveBadRequest()
    {
        var context = CrearContext("1", "x");
        var filter = new ValidarPaginacionAttribute();
        filter.OnActionExecuting(context);
        var badRequest = Assert.IsType<BadRequestObjectResult>(context.Result);
        var respuesta = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.Contains("tamanoPagina", respuesta.Resultado.Detalle[0]);
    }

    [Fact]
    public void OnActionExecuting_PaginaMenorAUno_DevuelveBadRequest()
    {
        var context = CrearContext("0", "10");
        var filter = new ValidarPaginacionAttribute();
        filter.OnActionExecuting(context);
        var badRequest = Assert.IsType<BadRequestObjectResult>(context.Result);
        var respuesta = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.Equal(400, respuesta.Resultado.Codigo);
    }

    [Fact]
    public void OnActionExecuting_TamanoPaginaMayorA100_DevuelveBadRequest()
    {
        var context = CrearContext("1", "101");
        var filter = new ValidarPaginacionAttribute();
        filter.OnActionExecuting(context);
        var badRequest = Assert.IsType<BadRequestObjectResult>(context.Result);
        var respuesta = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.Equal(400, respuesta.Resultado.Codigo);
    }

    [Fact]
    public void OnActionExecuting_ValoresValidos_NoEstableceResult()
    {
        var context = CrearContext("1", "20");
        context.ActionArguments["pagina"] = null;
        context.ActionArguments["tamanoPagina"] = null;
        var filter = new ValidarPaginacionAttribute();
        filter.OnActionExecuting(context);
        Assert.Null(context.Result);
        Assert.Equal(1, context.ActionArguments["pagina"]);
        Assert.Equal(20, context.ActionArguments["tamanoPagina"]);
    }
}
