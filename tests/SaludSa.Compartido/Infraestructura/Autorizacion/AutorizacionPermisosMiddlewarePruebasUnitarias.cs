using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Moq;
using SaludSa.Compartido.Infraestructura.Autorizacion;
using SaludSa.Compartido.Logging.Abstractions;
using System.Security.Claims;

namespace SaludSa.Compartido.PruebasUnitarias.Infraestructura.Autorizacion;

/// <summary>
/// Pruebas unitarias para <see cref="AutorizacionPermisosMiddleware"/>.
/// </summary>
public class AutorizacionPermisosMiddlewarePruebasUnitarias
{
    private readonly Mock<RequestDelegate> _mockNext;
    private readonly Mock<ILoggerPort> _mockLogger;

    public AutorizacionPermisosMiddlewarePruebasUnitarias()
    {
        _mockNext = new Mock<RequestDelegate>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    private static AutorizacionPermisosMiddleware CrearMiddleware(
        RequestDelegate next,
        ILoggerPort logger,
        bool habilitado = true,
        List<string>? rutasPublicas = null)
    {
        var opciones = new AutorizacionPermisosOptions
        {
            Habilitado = habilitado,
            RutasPublicas = rutasPublicas ?? []
        };
        var optionsSnapshot = new Mock<IOptions<AutorizacionPermisosOptions>>();
        optionsSnapshot.Setup(o => o.Value).Returns(opciones);
        return new AutorizacionPermisosMiddleware(next, logger, optionsSnapshot.Object);
    }

    [Fact]
    public async Task InvokeAsync_CuandoHabilitadoEsFalse_DeberiaLlamarNextSinValidar()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/privado";
        context.Request.Method = "GET";
        RequestDelegate next = ctx => { ctx.Response.StatusCode = 200; return Task.CompletedTask; };
        var middleware = CrearMiddleware(next, _mockLogger.Object, habilitado: false);

        await middleware.InvokeAsync(context);

        Assert.Equal(200, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_CuandoRutaEsPublica_DeberiaLlamarNextSinValidar()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/health";
        context.Request.Method = "GET";
        RequestDelegate next = ctx => { ctx.Response.StatusCode = 200; return Task.CompletedTask; };
        var middleware = CrearMiddleware(next, _mockLogger.Object);

        await middleware.InvokeAsync(context);

        Assert.Equal(200, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_CuandoUsuarioNoAutenticado_DeberiaRetornar401()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/privado";
        context.Request.Method = "GET";
        context.Response.Body = new MemoryStream();
        RequestDelegate next = _ => Task.CompletedTask;
        var middleware = CrearMiddleware(next, _mockLogger.Object);

        await middleware.InvokeAsync(context);

        Assert.Equal(401, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_CuandoUsuarioAutenticadoPeroSinHeaderAuthorization_DeberiaRetornar401()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/privado";
        context.Request.Method = "GET";
        context.Response.Body = new MemoryStream();
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "test")], "Test");
        context.User = new ClaimsPrincipal(identity);
        RequestDelegate next = _ => Task.CompletedTask;

        var middleware = CrearMiddleware(next, _mockLogger.Object);

        await middleware.InvokeAsync(context);

        Assert.Equal(401, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_CuandoRutaEsRaiz_DeberiaConsiderarPublicaYLlamarNext()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/";
        context.Request.Method = "GET";
        RequestDelegate next = ctx => { ctx.Response.StatusCode = 200; return Task.CompletedTask; };
        var middleware = CrearMiddleware(next, _mockLogger.Object);

        await middleware.InvokeAsync(context);

        Assert.Equal(200, context.Response.StatusCode);
    }
}
