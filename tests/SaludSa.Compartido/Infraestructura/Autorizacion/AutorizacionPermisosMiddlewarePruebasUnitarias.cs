using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using SaludSa.Autenticacion.Api.Grpc;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Infraestructura.Autorizacion;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.PruebasUnitarias.Grpc.Clientes;
using System.Security.Claims;

namespace SaludSa.Compartido.PruebasUnitarias.Infraestructura.Autorizacion;

/// <summary>
/// Pruebas unitarias para <see cref="AutorizacionPermisosMiddleware"/> y <see cref="AutorizacionPermisosMiddlewareExtensions"/>.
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

    private static HttpContext CrearContextoConClienteGrpc(ValidarAccesoRespuesta respuesta)
    {
        var channel = GrpcChannel.ForAddress("http://127.0.0.1");
        var stub = new AutenticacionGrpcClientStub(
            channel,
            _ => new AsyncUnaryCall<ValidarAccesoRespuesta>(
                Task.FromResult(respuesta),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));
        var logger = new Mock<ILoggerPort>().Object;
        var client = new AutenticacionGrpcClient(stub, logger);
        var services = new ServiceCollection();
        services.AddSingleton(client);
        var context = new DefaultHttpContext();
        context.RequestServices = services.BuildServiceProvider();
        return context;
    }

    #region Constructor

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        RequestDelegate next = _ => Task.CompletedTask;
        var opciones = new Mock<IOptions<AutorizacionPermisosOptions>>();
        opciones.Setup(o => o.Value).Returns(new AutorizacionPermisosOptions());

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new AutorizacionPermisosMiddleware(next, null!, opciones.Object));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConOpcionesNull_DeberiaLanzarArgumentNullException()
    {
        RequestDelegate next = _ => Task.CompletedTask;
        var logger = new Mock<ILoggerPort>().Object;

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new AutorizacionPermisosMiddleware(next, logger, null!));
        Assert.Equal("opciones", ex.ParamName);
    }

    #endregion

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

    [Fact]
    public async Task InvokeAsync_ConTokenBearerYAccesoPermitido_DeberiaLlamarNext()
    {
        var context = CrearContextoConClienteGrpc(new ValidarAccesoRespuesta { Permitido = true });
        context.Request.Path = "/api/privado";
        context.Request.Method = "GET";
        context.Request.Headers.Authorization = "Bearer token-valido";
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "test")], "Test");
        context.User = new ClaimsPrincipal(identity);
        context.Response.Body = new MemoryStream();
        var nextInvocado = false;
        RequestDelegate next = _ => { nextInvocado = true; return Task.CompletedTask; };
        var middleware = CrearMiddleware(next, _mockLogger.Object);

        await middleware.InvokeAsync(context);

        Assert.True(nextInvocado);
        Assert.Equal(200, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_ConTokenBearerYAccesoDenegadoPermisoDenegado_DeberiaRetornar403()
    {
        var context = CrearContextoConClienteGrpc(new ValidarAccesoRespuesta
        {
            Permitido = false,
            CodigoError = "PERMISO_DENEGADO",
            Mensaje = "Sin permiso"
        });
        context.Request.Path = "/api/privado";
        context.Request.Method = "GET";
        context.Request.Headers.Authorization = "Bearer token";
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "test")], "Test");
        context.User = new ClaimsPrincipal(identity);
        context.Response.Body = new MemoryStream();
        RequestDelegate next = _ => Task.CompletedTask;
        var middleware = CrearMiddleware(next, _mockLogger.Object);

        await middleware.InvokeAsync(context);

        Assert.Equal(403, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_ConTokenBearerYAccesoDenegadoTokenInvalido_DeberiaRetornar401()
    {
        var context = CrearContextoConClienteGrpc(new ValidarAccesoRespuesta
        {
            Permitido = false,
            CodigoError = "TOKEN_INVALIDO",
            Mensaje = "Token inválido"
        });
        context.Request.Path = "/api/privado";
        context.Request.Method = "GET";
        context.Request.Headers.Authorization = "Bearer token";
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "test")], "Test");
        context.User = new ClaimsPrincipal(identity);
        context.Response.Body = new MemoryStream();
        RequestDelegate next = _ => Task.CompletedTask;
        var middleware = CrearMiddleware(next, _mockLogger.Object);

        await middleware.InvokeAsync(context);

        Assert.Equal(401, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_ConTokenBearerYAccesoDenegadoErrorValidacion_DeberiaRetornar503()
    {
        var context = CrearContextoConClienteGrpc(new ValidarAccesoRespuesta
        {
            Permitido = false,
            CodigoError = "ERROR_VALIDACION",
            Mensaje = "Error al validar"
        });
        context.Request.Path = "/api/privado";
        context.Request.Method = "GET";
        context.Request.Headers.Authorization = "Bearer token";
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "test")], "Test");
        context.User = new ClaimsPrincipal(identity);
        context.Response.Body = new MemoryStream();
        RequestDelegate next = _ => Task.CompletedTask;
        var middleware = CrearMiddleware(next, _mockLogger.Object);

        await middleware.InvokeAsync(context);

        Assert.Equal(503, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_ConTokenBearerYAccesoDenegadoSesionInactiva_DeberiaRetornar401()
    {
        var context = CrearContextoConClienteGrpc(new ValidarAccesoRespuesta
        {
            Permitido = false,
            CodigoError = "SESION_INACTIVA",
            Mensaje = "Sesión expirada"
        });
        context.Request.Path = "/api/privado";
        context.Request.Method = "GET";
        context.Request.Headers.Authorization = "Bearer token";
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "test")], "Test");
        context.User = new ClaimsPrincipal(identity);
        context.Response.Body = new MemoryStream();
        RequestDelegate next = _ => Task.CompletedTask;
        var middleware = CrearMiddleware(next, _mockLogger.Object);

        await middleware.InvokeAsync(context);

        Assert.Equal(401, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_ConTokenBearerYAccesoDenegadoErrorInesperado_DeberiaRetornar503()
    {
        var context = CrearContextoConClienteGrpc(new ValidarAccesoRespuesta
        {
            Permitido = false,
            CodigoError = "ERROR_INESPERADO",
            Mensaje = "Error inesperado al validar"
        });
        context.Request.Path = "/api/privado";
        context.Request.Method = "GET";
        context.Request.Headers.Authorization = "Bearer token";
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "test")], "Test");
        context.User = new ClaimsPrincipal(identity);
        context.Response.Body = new MemoryStream();
        RequestDelegate next = _ => Task.CompletedTask;
        var middleware = CrearMiddleware(next, _mockLogger.Object);

        await middleware.InvokeAsync(context);

        Assert.Equal(503, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_ConTokenBearerYAccesoDenegadoCodigoErrorVacio_DeberiaRetornar403()
    {
        var context = CrearContextoConClienteGrpc(new ValidarAccesoRespuesta
        {
            Permitido = false,
            CodigoError = "",
            Mensaje = "Sin permiso"
        });
        context.Request.Path = "/api/privado";
        context.Request.Method = "GET";
        context.Request.Headers.Authorization = "Bearer token";
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "test")], "Test");
        context.User = new ClaimsPrincipal(identity);
        context.Response.Body = new MemoryStream();
        RequestDelegate next = _ => Task.CompletedTask;
        var middleware = CrearMiddleware(next, _mockLogger.Object);

        await middleware.InvokeAsync(context);

        Assert.Equal(403, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_CuandoServicioGrpcNoRegistrado_DeberiaRetornar503()
    {
        var context = new DefaultHttpContext();
        context.RequestServices = new ServiceCollection().BuildServiceProvider();
        context.Request.Path = "/api/privado";
        context.Request.Method = "GET";
        context.Request.Headers.Authorization = "Bearer token";
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "test")], "Test");
        context.User = new ClaimsPrincipal(identity);
        context.Response.Body = new MemoryStream();
        RequestDelegate next = _ => Task.CompletedTask;
        var middleware = CrearMiddleware(next, _mockLogger.Object);

        await middleware.InvokeAsync(context);

        Assert.Equal(503, context.Response.StatusCode);
        _mockLogger.Verify(
            x => x.Error(It.IsAny<string>(), It.IsAny<Exception>()),
            Times.Once);
    }

    [Fact]
    public async Task InvokeAsync_CuandoRutaEsSwagger_DeberiaConsiderarPublicaYLlamarNext()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/swagger/index.html";
        context.Request.Method = "GET";
        RequestDelegate next = ctx => { ctx.Response.StatusCode = 200; return Task.CompletedTask; };
        var middleware = CrearMiddleware(next, _mockLogger.Object);

        await middleware.InvokeAsync(context);

        Assert.Equal(200, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_CuandoRutaEsSalud_DeberiaConsiderarPublicaYLlamarNext()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/salud";
        context.Request.Method = "GET";
        RequestDelegate next = ctx => { ctx.Response.StatusCode = 200; return Task.CompletedTask; };
        var middleware = CrearMiddleware(next, _mockLogger.Object);

        await middleware.InvokeAsync(context);

        Assert.Equal(200, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_CuandoRutaPublicaConfigurada_DeberiaLlamarNext()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/publico/v1";
        context.Request.Method = "GET";
        RequestDelegate next = ctx => { ctx.Response.StatusCode = 200; return Task.CompletedTask; };
        var middleware = CrearMiddleware(next, _mockLogger.Object, rutasPublicas: ["/api/publico"]);

        await middleware.InvokeAsync(context);

        Assert.Equal(200, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_CuandoRutaGrpc_DeberiaConsiderarPublicaYLlamarNext()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/servicio.paquete/Metodo";
        context.Request.Method = "POST";
        RequestDelegate next = ctx => { ctx.Response.StatusCode = 200; return Task.CompletedTask; };
        var middleware = CrearMiddleware(next, _mockLogger.Object);

        await middleware.InvokeAsync(context);

        Assert.Equal(200, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_CuandoNextLanzaExcepcion_DeberiaResponder500YLoggear()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/health";
        context.Request.Method = "GET";
        context.Response.Body = new MemoryStream();
        RequestDelegate next = _ => throw new InvalidOperationException("Error en pipeline");
        var middleware = CrearMiddleware(next, _mockLogger.Object);

        await middleware.InvokeAsync(context);

        Assert.Equal(500, context.Response.StatusCode);
        _mockLogger.Verify(
            x => x.Error(It.IsAny<string>(), It.IsAny<Exception>()),
            Times.Once);
    }

    [Fact]
    public void UseAutorizacionPermisos_SinConfigurarOpciones_DeberiaRegistrarMiddleware()
    {
        var services = new ServiceCollection();
        services.Configure<AutorizacionPermisosOptions>(_ => { });
        var app = new ApplicationBuilder(services.BuildServiceProvider());

        var result = app.UseAutorizacionPermisos();

        Assert.NotNull(result);
    }

    [Fact]
    public void UseAutorizacionPermisos_ConConfigurarOpciones_DeberiaRegistrarMiddlewareYAplicarOpciones()
    {
        var services = new ServiceCollection();
        services.Configure<AutorizacionPermisosOptions>(opciones =>
        {
            opciones.Habilitado = true;
            opciones.RutasPublicas.Add("/custom");
        });
        var app = new ApplicationBuilder(services.BuildServiceProvider());

        var result = app.UseAutorizacionPermisos(opciones =>
        {
            opciones.RutasPublicas.Add("/api/publico");
        });

        Assert.NotNull(result);
    }

    [Fact]
    public void ConfigurarAutorizacionPermisos_CuandoClaveGrpcNoDefinida_DeberiaLanzarInvalidOperationException()
    {
        var config = new ConfigurationBuilder().Build();
        var services = new ServiceCollection();

        var ex = Assert.Throws<InvalidOperationException>(() =>
            services.ConfigurarAutorizacionPermisos(config));
        Assert.Contains("gRPC:AutenticacionUrl", ex.Message);
    }
}
