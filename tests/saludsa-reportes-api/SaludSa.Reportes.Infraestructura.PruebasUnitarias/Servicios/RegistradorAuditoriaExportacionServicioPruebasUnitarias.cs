using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Moq;
using Reportes.Aplicacion.Contratos;
using Reportes.Infraestructura.Servicios;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="RegistradorAuditoriaExportacionServicio"/>.
/// </summary>
public class RegistradorAuditoriaExportacionServicioPruebasUnitarias
{
    private const string ServicioOrigenEsperado = "Reportes.Api";

    private static RegistradorAuditoriaExportacionServicio CrearServicio(
        IAuditoriaPort auditoria,
        ILoggerPort logger,
        IObtenerContextoHttpParaAuditoria obtenerContextoHttp,
        IHttpContextAccessor? httpContextAccessor = null,
        IObtenerNombrePerfilPorUsuario? obtenerNombrePerfil = null)
    {
        return new RegistradorAuditoriaExportacionServicio(
            auditoria,
            logger,
            ServicioOrigenEsperado,
            obtenerContextoHttp,
            httpContextAccessor,
            obtenerNombrePerfil);
    }

    private static (Mock<IAuditoriaPort>, Mock<ILoggerPort>, Mock<IObtenerContextoHttpParaAuditoria>) CrearMocksMinimos()
    {
        var mockAuditoria = new Mock<IAuditoriaPort>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockObtenerContexto = new Mock<IObtenerContextoHttpParaAuditoria>();
        mockObtenerContexto.Setup(c => c.ObtenerUsuarioAuditoria(It.IsAny<ClaimsPrincipal?>())).Returns((string?)null);
        return (mockAuditoria, mockLogger, mockObtenerContexto);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        var (mockAuditoria, mockLogger, mockObtenerContexto) = CrearMocksMinimos();

        var servicio = CrearServicio(mockAuditoria.Object, mockLogger.Object, mockObtenerContexto.Object);

        Assert.NotNull(servicio);
    }

    [Fact]
    public void Constructor_ConAuditoriaNull_DeberiaLanzarArgumentNullException()
    {
        var (_, mockLogger, mockObtenerContexto) = CrearMocksMinimos();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new RegistradorAuditoriaExportacionServicio(
                null!,
                mockLogger.Object,
                ServicioOrigenEsperado,
                mockObtenerContexto.Object));

        Assert.Equal("auditoria", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var (mockAuditoria, _, mockObtenerContexto) = CrearMocksMinimos();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new RegistradorAuditoriaExportacionServicio(
                mockAuditoria.Object,
                null!,
                ServicioOrigenEsperado,
                mockObtenerContexto.Object));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioOrigenNull_DeberiaLanzarArgumentNullException()
    {
        var (mockAuditoria, mockLogger, mockObtenerContexto) = CrearMocksMinimos();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new RegistradorAuditoriaExportacionServicio(
                mockAuditoria.Object,
                mockLogger.Object,
                null!,
                mockObtenerContexto.Object));

        Assert.Equal("servicioOrigen", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConObtenerContextoHttpNull_DeberiaLanzarArgumentNullException()
    {
        var (mockAuditoria, mockLogger, _) = CrearMocksMinimos();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new RegistradorAuditoriaExportacionServicio(
                mockAuditoria.Object,
                mockLogger.Object,
                ServicioOrigenEsperado,
                null!));

        Assert.Equal("obtenerContextoHttp", ex.ParamName);
    }

    [Fact]
    public async Task RegistrarConsultaAsync_ConFiltrosNull_DeberiaRegistrarEventoConFiltrosAplicadosNull()
    {
        var (mockAuditoria, mockLogger, mockObtenerContexto) = CrearMocksMinimos();
        ReporteEvento? eventoCapturado = null;
        mockAuditoria.Setup(a => a.RegistrarEventoAsync(It.IsAny<ReporteEvento>()))
            .Callback<ReporteEvento>(e => eventoCapturado = e)
            .Returns(Task.CompletedTask);

        var servicio = CrearServicio(mockAuditoria.Object, mockLogger.Object, mockObtenerContexto.Object);

        await servicio.RegistrarConsultaAsync(
            "Alertas",
            "Reventas",
            null,
            100,
            "Exitoso",
            null,
            CancellationToken.None);

        Assert.NotNull(eventoCapturado);
        Assert.Null(eventoCapturado.FiltrosAplicados);
        Assert.Equal("Alertas", eventoCapturado.TipoReporte);
        Assert.Equal("Reventas", eventoCapturado.Subreporte);
        Assert.Equal("Consultar", eventoCapturado.Accion);
        Assert.Equal(100, eventoCapturado.CantidadRegistros);
        Assert.Equal("Exitoso", eventoCapturado.ResultadoOperacion);
        Assert.Equal(ServicioOrigenEsperado, eventoCapturado.ServicioOrigen);
    }

    [Fact]
    public async Task RegistrarConsultaAsync_ConFiltrosObjeto_DeberiaSerializarFiltrosAplicados()
    {
        var (mockAuditoria, mockLogger, mockObtenerContexto) = CrearMocksMinimos();
        ReporteEvento? eventoCapturado = null;
        mockAuditoria.Setup(a => a.RegistrarEventoAsync(It.IsAny<ReporteEvento>()))
            .Callback<ReporteEvento>(e => eventoCapturado = e)
            .Returns(Task.CompletedTask);

        var servicio = CrearServicio(mockAuditoria.Object, mockLogger.Object, mockObtenerContexto.Object);
        var filtros = new { FechaInicio = "2024-01-01", Estado = "Activo" };

        await servicio.RegistrarConsultaAsync(
            "Ventas",
            null,
            filtros,
            50,
            "Exitoso",
            null,
            CancellationToken.None);

        Assert.NotNull(eventoCapturado);
        Assert.NotNull(eventoCapturado.FiltrosAplicados);
        Assert.Contains("FechaInicio", eventoCapturado.FiltrosAplicados);
        Assert.Contains("2024-01-01", eventoCapturado.FiltrosAplicados);
    }

    [Fact]
    public async Task RegistrarConsultaAsync_SinHttpContext_DeberiaAsignarCorrelacionIdComoGuid()
    {
        var (mockAuditoria, mockLogger, mockObtenerContexto) = CrearMocksMinimos();
        var httpAccessor = new Mock<IHttpContextAccessor>();
        httpAccessor.Setup(h => h.HttpContext).Returns((HttpContext?)null);

        ReporteEvento? eventoCapturado = null;
        mockAuditoria.Setup(a => a.RegistrarEventoAsync(It.IsAny<ReporteEvento>()))
            .Callback<ReporteEvento>(e => eventoCapturado = e)
            .Returns(Task.CompletedTask);

        var servicio = CrearServicio(
            mockAuditoria.Object,
            mockLogger.Object,
            mockObtenerContexto.Object,
            httpAccessor.Object);

        await servicio.RegistrarConsultaAsync("Reporte", null, null, null, "Exitoso", null, CancellationToken.None);

        Assert.NotNull(eventoCapturado);
        Assert.NotNull(eventoCapturado.CorrelacionId);
        Assert.True(Guid.TryParse(eventoCapturado.CorrelacionId, out _));
    }

    [Fact]
    public async Task RegistrarConsultaAsync_ConHttpContext_DeberiaEnriquecerEventoConUsuarioEIp()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.TraceIdentifier = "trace-123";
        var identity = new ClaimsIdentity();
        identity.AddClaim(new Claim(ClaimTypes.Name, "usuario@test.com"));
        identity.AddClaim(new Claim("sub", Guid.NewGuid().ToString()));
        identity.AddClaim(new Claim("id_compania", Guid.NewGuid().ToString()));
        httpContext.User = new ClaimsPrincipal(identity);
        httpContext.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("192.168.1.1");

        var httpAccessor = new Mock<IHttpContextAccessor>();
        httpAccessor.Setup(h => h.HttpContext).Returns(httpContext);

        var mockObtenerContexto = new Mock<IObtenerContextoHttpParaAuditoria>();
        mockObtenerContexto.Setup(c => c.ObtenerUsuarioAuditoria(It.IsAny<ClaimsPrincipal?>())).Returns("usuario@test.com");
        mockObtenerContexto.Setup(c => c.ObtenerIpCliente(It.IsAny<HttpContext?>())).Returns("192.168.1.1");

        var (mockAuditoria, mockLogger, _) = CrearMocksMinimos();
        ReporteEvento? eventoCapturado = null;
        mockAuditoria.Setup(a => a.RegistrarEventoAsync(It.IsAny<ReporteEvento>()))
            .Callback<ReporteEvento>(e => eventoCapturado = e)
            .Returns(Task.CompletedTask);

        var servicio = CrearServicio(
            mockAuditoria.Object,
            mockLogger.Object,
            mockObtenerContexto.Object,
            httpAccessor.Object);

        await servicio.RegistrarConsultaAsync("Reporte", null, null, null, "Exitoso", null, CancellationToken.None);

        Assert.NotNull(eventoCapturado);
        Assert.Equal("usuario@test.com", eventoCapturado.Usuario);
        Assert.Equal("192.168.1.1", eventoCapturado.IpCliente);
        Assert.Equal("trace-123", eventoCapturado.CorrelacionId);
    }

    [Fact]
    public async Task RegistrarConsultaAsync_CuandoAuditoriaLanzaExcepcion_DeberiaLoguearErrorYNoRelanzar()
    {
        var (mockAuditoria, mockLogger, mockObtenerContexto) = CrearMocksMinimos();
        mockAuditoria.Setup(a => a.RegistrarEventoAsync(It.IsAny<ReporteEvento>()))
            .ThrowsAsync(new InvalidOperationException("Error de Event Grid"));

        var servicio = CrearServicio(mockAuditoria.Object, mockLogger.Object, mockObtenerContexto.Object);

        await servicio.RegistrarConsultaAsync("Reporte", null, null, null, "Exitoso", null, CancellationToken.None);

        mockLogger.Verify(
            l => l.Error(
                It.IsAny<string>(),
                It.IsAny<InvalidOperationException>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task RegistrarAsync_ConRequestValido_DeberiaRegistrarEventoConDatosCorrectos()
    {
        var (mockAuditoria, mockLogger, mockObtenerContexto) = CrearMocksMinimos();
        ReporteEvento? eventoCapturado = null;
        mockAuditoria.Setup(a => a.RegistrarEventoAsync(It.IsAny<ReporteEvento>()))
            .Callback<ReporteEvento>(e => eventoCapturado = e)
            .Returns(Task.CompletedTask);

        var servicio = CrearServicio(mockAuditoria.Object, mockLogger.Object, mockObtenerContexto.Object);
        var request = new RegistrarAuditoriaExportacionRequest(
            "Ventas",
            "VentasDesempeno",
            new { Mes = 1 },
            "reporte.xlsx",
            1024L,
            200,
            "Exitoso",
            null);

        await servicio.RegistrarAsync(request, CancellationToken.None);

        Assert.NotNull(eventoCapturado);
        Assert.Equal("Ventas", eventoCapturado.TipoReporte);
        Assert.Equal("VentasDesempeno", eventoCapturado.Subreporte);
        Assert.Equal("Exportar", eventoCapturado.Accion);
        Assert.NotNull(eventoCapturado.FiltrosAplicados);
        Assert.Contains("Mes", eventoCapturado.FiltrosAplicados);
        Assert.Equal("reporte.xlsx", eventoCapturado.NombreArchivo);
        Assert.Equal(1024L, eventoCapturado.TamanoArchivoBytes);
        Assert.Equal(200, eventoCapturado.CantidadRegistros);
        Assert.Equal("Exitoso", eventoCapturado.ResultadoOperacion);
        Assert.Equal(ServicioOrigenEsperado, eventoCapturado.ServicioOrigen);
    }

    [Fact]
    public async Task RegistrarAsync_CuandoAuditoriaLanzaExcepcion_DeberiaLoguearErrorYNoRelanzar()
    {
        var (mockAuditoria, mockLogger, mockObtenerContexto) = CrearMocksMinimos();
        mockAuditoria.Setup(a => a.RegistrarEventoAsync(It.IsAny<ReporteEvento>()))
            .ThrowsAsync(new InvalidOperationException("Error de auditoría"));

        var servicio = CrearServicio(mockAuditoria.Object, mockLogger.Object, mockObtenerContexto.Object);
        var request = new RegistrarAuditoriaExportacionRequest(
            "Alertas",
            null,
            null,
            "archivo.xlsx",
            null,
            null,
            "Exitoso",
            null);

        await servicio.RegistrarAsync(request, CancellationToken.None);

        mockLogger.Verify(
            l => l.Error(
                It.IsAny<string>(),
                It.IsAny<InvalidOperationException>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public void GenerarNombreArchivo_SinHttpContext_DeberiaUsarAnonEnUsuario()
    {
        var httpAccessor = new Mock<IHttpContextAccessor>();
        httpAccessor.Setup(h => h.HttpContext).Returns((HttpContext?)null);

        var mockObtenerContexto = new Mock<IObtenerContextoHttpParaAuditoria>();
        mockObtenerContexto.Setup(c => c.ObtenerUsuarioAuditoria(null)).Returns((string?)null);

        var (mockAuditoria, mockLogger, _) = CrearMocksMinimos();

        var servicio = CrearServicio(
            mockAuditoria.Object,
            mockLogger.Object,
            mockObtenerContexto.Object,
            httpAccessor.Object);

        var nombre = servicio.GenerarNombreArchivo("Ventas");

        Assert.StartsWith("RptVentas_anon_", nombre);
        Assert.EndsWith(".xlsx", nombre);
        mockObtenerContexto.Verify(c => c.ObtenerUsuarioAuditoria(It.IsAny<ClaimsPrincipal?>()), Times.Once);
    }

    [Fact]
    public void GenerarNombreArchivo_ConUsuarioValido_DeberiaIncluirUsuarioEnNombre()
    {
        var identity = new ClaimsIdentity();
        identity.AddClaim(new Claim(ClaimTypes.Name, "usuario.prueba"));
        var user = new ClaimsPrincipal(identity);
        var httpContext = new DefaultHttpContext();
        httpContext.User = user;

        var httpAccessor = new Mock<IHttpContextAccessor>();
        httpAccessor.Setup(h => h.HttpContext).Returns(httpContext);

        var mockObtenerContexto = new Mock<IObtenerContextoHttpParaAuditoria>();
        mockObtenerContexto.Setup(c => c.ObtenerUsuarioAuditoria(It.IsAny<ClaimsPrincipal?>())).Returns("usuario.prueba");

        var (mockAuditoria, mockLogger, _) = CrearMocksMinimos();

        var servicio = CrearServicio(
            mockAuditoria.Object,
            mockLogger.Object,
            mockObtenerContexto.Object,
            httpAccessor.Object);

        var nombre = servicio.GenerarNombreArchivo("Alertas");

        Assert.StartsWith("RptAlertas_usuario.prueba_", nombre);
        Assert.EndsWith(".xlsx", nombre);
    }

    [Fact]
    public void GenerarNombreArchivo_ConUsuarioConCaracteresInvalidos_DeberiaReemplazarConGuionesBajos()
    {
        var httpContext = new DefaultHttpContext();
        var identity = new ClaimsIdentity();
        identity.AddClaim(new Claim(ClaimTypes.Name, "user/\\:file*?.txt"));
        httpContext.User = new ClaimsPrincipal(identity);

        var httpAccessor = new Mock<IHttpContextAccessor>();
        httpAccessor.Setup(h => h.HttpContext).Returns(httpContext);

        var mockObtenerContexto = new Mock<IObtenerContextoHttpParaAuditoria>();
        mockObtenerContexto.Setup(c => c.ObtenerUsuarioAuditoria(It.IsAny<ClaimsPrincipal?>()))
            .Returns("user/\\:file*?.txt");

        var (mockAuditoria, mockLogger, _) = CrearMocksMinimos();

        var servicio = CrearServicio(
            mockAuditoria.Object,
            mockLogger.Object,
            mockObtenerContexto.Object,
            httpAccessor.Object);

        var nombre = servicio.GenerarNombreArchivo("Reporte");

        Assert.StartsWith("RptReporte_", nombre);
        Assert.DoesNotContain("/", nombre);
        Assert.DoesNotContain("\\", nombre);
        Assert.DoesNotContain(":", nombre);
        Assert.DoesNotContain("*", nombre);
        Assert.DoesNotContain("?", nombre);
        Assert.EndsWith(".xlsx", nombre);
    }

    [Fact]
    public async Task RegistrarConsultaAsync_ConObtenerNombrePerfilYUsuarioConId_DeberiaAsignarPerfilAlEvento()
    {
        var idUsuario = Guid.NewGuid();
        var identity = new ClaimsIdentity();
        identity.AddClaim(new Claim("sub", idUsuario.ToString()));
        var httpContext = new DefaultHttpContext();
        httpContext.User = new ClaimsPrincipal(identity);
        httpContext.TraceIdentifier = "trace-456";

        var httpAccessor = new Mock<IHttpContextAccessor>();
        httpAccessor.Setup(h => h.HttpContext).Returns(httpContext);

        var mockObtenerContexto = new Mock<IObtenerContextoHttpParaAuditoria>();
        mockObtenerContexto.Setup(c => c.ObtenerUsuarioAuditoria(It.IsAny<ClaimsPrincipal?>())).Returns("usuario");
        mockObtenerContexto.Setup(c => c.ObtenerIpCliente(It.IsAny<HttpContext?>())).Returns("127.0.0.1");

        var mockObtenerPerfil = new Mock<IObtenerNombrePerfilPorUsuario>();
        mockObtenerPerfil.Setup(p => p.ObtenerNombrePerfilAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync("Administrador");

        var (mockAuditoria, mockLogger, _) = CrearMocksMinimos();
        ReporteEvento? eventoCapturado = null;
        mockAuditoria.Setup(a => a.RegistrarEventoAsync(It.IsAny<ReporteEvento>()))
            .Callback<ReporteEvento>(e => eventoCapturado = e)
            .Returns(Task.CompletedTask);

        var servicio = CrearServicio(
            mockAuditoria.Object,
            mockLogger.Object,
            mockObtenerContexto.Object,
            httpAccessor.Object,
            mockObtenerPerfil.Object);

        await servicio.RegistrarConsultaAsync("Reporte", null, null, null, "Exitoso", null, CancellationToken.None);

        Assert.NotNull(eventoCapturado);
        Assert.Equal("Administrador", eventoCapturado.Perfil);
    }

    [Fact]
    public async Task RegistrarConsultaAsync_CuandoObtenerPerfilLanzaExcepcion_DeberiaAsignarPerfilNullYLoguearWarning()
    {
        var idUsuario = Guid.NewGuid();
        var identity = new ClaimsIdentity();
        identity.AddClaim(new Claim("sub", idUsuario.ToString()));
        var httpContext = new DefaultHttpContext();
        httpContext.User = new ClaimsPrincipal(identity);

        var httpAccessor = new Mock<IHttpContextAccessor>();
        httpAccessor.Setup(h => h.HttpContext).Returns(httpContext);

        var mockObtenerContexto = new Mock<IObtenerContextoHttpParaAuditoria>();
        mockObtenerContexto.Setup(c => c.ObtenerUsuarioAuditoria(It.IsAny<ClaimsPrincipal?>())).Returns("usuario");
        mockObtenerContexto.Setup(c => c.ObtenerIpCliente(It.IsAny<HttpContext?>())).Returns((string?)null);

        var mockObtenerPerfil = new Mock<IObtenerNombrePerfilPorUsuario>();
        mockObtenerPerfil.Setup(p => p.ObtenerNombrePerfilAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error gRPC"));

        var (mockAuditoria, mockLogger, _) = CrearMocksMinimos();
        ReporteEvento? eventoCapturado = null;
        mockAuditoria.Setup(a => a.RegistrarEventoAsync(It.IsAny<ReporteEvento>()))
            .Callback<ReporteEvento>(e => eventoCapturado = e)
            .Returns(Task.CompletedTask);

        var servicio = CrearServicio(
            mockAuditoria.Object,
            mockLogger.Object,
            mockObtenerContexto.Object,
            httpAccessor.Object,
            mockObtenerPerfil.Object);

        await servicio.RegistrarConsultaAsync("Reporte", null, null, null, "Exitoso", null, CancellationToken.None);

        Assert.NotNull(eventoCapturado);
        Assert.Null(eventoCapturado.Perfil);
        mockLogger.Verify(
            l => l.Warning(
                It.IsAny<string>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }
}
