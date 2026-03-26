using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Moq;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.Puertos;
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
        IObtenerNombrePerfilPorUsuario? obtenerNombrePerfil = null,
        IAsignadorSecuencialDescargaServicio? asignadorSecuencial = null,
        IConfiguration? configuration = null)
    {
        var opciones = new OpcionesRegistradorAuditoria(
            Configuration: configuration,
            HttpContextAccessor: httpContextAccessor,
            ObtenerNombrePerfil: obtenerNombrePerfil,
            AsignadorSecuencial: asignadorSecuencial);
        return new RegistradorAuditoriaExportacionServicio(
            auditoria,
            logger,
            ServicioOrigenEsperado,
            obtenerContextoHttp,
            opciones);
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

    [Fact]
    public async Task GenerarNombreArchivoAsync_SinAsignadorSecuencial_DeberiaRetornarNombreConTimestamp()
    {
        var (mockAuditoria, mockLogger, mockObtenerContexto) = CrearMocksMinimos();
        var servicio = CrearServicio(mockAuditoria.Object, mockLogger.Object, mockObtenerContexto.Object);

        var nombre = await servicio.GenerarNombreArchivoAsync("Ventas");

        Assert.NotNull(nombre);
        Assert.StartsWith("RptVentas_", nombre);
        Assert.EndsWith(".xlsx", nombre);
        // Sin asignador secuencial se usa timestamp (14 dígitos yyyyMMddHHmmss) en lugar de secuencial
        var sinPrefijoNiExtension = nombre.AsSpan("RptVentas_".Length, nombre.Length - "RptVentas_".Length - ".xlsx".Length);
        var ultimoGuion = sinPrefijoNiExtension.LastIndexOf('_');
        Assert.True(ultimoGuion >= 0);
        var sufijo = sinPrefijoNiExtension.Slice(ultimoGuion + 1);
        Assert.Equal(14, sufijo.Length);
        Assert.True(sufijo.IndexOfAnyExcept("0123456789") < 0, "El sufijo debe ser un timestamp numérico de 14 dígitos.");
    }

    [Fact]
    public async Task GenerarNombreArchivoAsync_ConAsignadorConfigurado_DeberiaRetornarNombreFormatoCorrecto()
    {
        var mockAsignador = new Mock<IAsignadorSecuencialDescargaServicio>();
        mockAsignador
            .Setup(a => a.ObtenerSiguienteSecuencialAsync(
                "Ventas",
                "anon",
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(5);

        var (mockAuditoria, mockLogger, mockObtenerContexto) = CrearMocksMinimos();
        mockObtenerContexto.Setup(c => c.ObtenerUsuarioAuditoria(It.IsAny<ClaimsPrincipal?>())).Returns((string?)null);

        var servicio = CrearServicio(
            mockAuditoria.Object,
            mockLogger.Object,
            mockObtenerContexto.Object,
            asignadorSecuencial: mockAsignador.Object);

        var nombre = await servicio.GenerarNombreArchivoAsync("Ventas");

        Assert.NotNull(nombre);
        Assert.StartsWith("RptVentas_General_anon_", nombre);
        Assert.EndsWith(".xlsx", nombre);
        Assert.Contains("_0005", nombre);
    }

    [Fact]
    public async Task GenerarNombreArchivoAsync_ConUsuarioYAsignador_DeberiaIncluirUsuarioEnNombre()
    {
        var mockAsignador = new Mock<IAsignadorSecuencialDescargaServicio>();
        mockAsignador
            .Setup(a => a.ObtenerSiguienteSecuencialAsync(
                "Totales",
                "juan_perez",
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(42);

        var httpContext = new DefaultHttpContext();
        var identity = new ClaimsIdentity();
        identity.AddClaim(new Claim(ClaimTypes.Name, "juan perez"));
        httpContext.User = new ClaimsPrincipal(identity);

        var httpAccessor = new Mock<IHttpContextAccessor>();
        httpAccessor.Setup(h => h.HttpContext).Returns(httpContext);

        var mockObtenerContexto = new Mock<IObtenerContextoHttpParaAuditoria>();
        mockObtenerContexto.Setup(c => c.ObtenerUsuarioAuditoria(It.IsAny<ClaimsPrincipal?>())).Returns("juan perez");

        var (mockAuditoria, mockLogger, _) = CrearMocksMinimos();
        var servicio = CrearServicio(
            mockAuditoria.Object,
            mockLogger.Object,
            mockObtenerContexto.Object,
            httpAccessor.Object,
            asignadorSecuencial: mockAsignador.Object);

        var nombre = await servicio.GenerarNombreArchivoAsync("Totales");

        Assert.NotNull(nombre);
        Assert.Contains("juan_perez", nombre);
        Assert.Contains("_0042", nombre);
    }

    [Fact]
    public async Task GenerarNombreArchivoAsync_ConFechasFiltro_DeberiaPasarlasAlAsignador()
    {
        var fechaDesde = new DateTime(2024, 1, 1);
        var fechaHasta = new DateTime(2024, 12, 31);

        var mockAsignador = new Mock<IAsignadorSecuencialDescargaServicio>();
        mockAsignador
            .Setup(a => a.ObtenerSiguienteSecuencialAsync(
                "Cancelaciones",
                "anon",
                fechaDesde,
                fechaHasta,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var (mockAuditoria, mockLogger, mockObtenerContexto) = CrearMocksMinimos();
        var servicio = CrearServicio(
            mockAuditoria.Object,
            mockLogger.Object,
            mockObtenerContexto.Object,
            asignadorSecuencial: mockAsignador.Object);

        await servicio.GenerarNombreArchivoAsync("Cancelaciones", fechaDesdeFiltro: fechaDesde, fechaHastaFiltro: fechaHasta);

        mockAsignador.Verify(
            a => a.ObtenerSiguienteSecuencialAsync(
                "Cancelaciones",
                "anon",
                fechaDesde,
                fechaHasta,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GenerarNombreArchivoAsync_ConConfiguracionDigitos_DeberiaUsarCantidadDigitos()
    {
        var configData = new Dictionary<string, string?> { ["Reportes:SecuencialDescargaDigitos"] = "6" };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(configData!).Build();

        var mockAsignador = new Mock<IAsignadorSecuencialDescargaServicio>();
        mockAsignador
            .Setup(a => a.ObtenerSiguienteSecuencialAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(123);

        var (mockAuditoria, mockLogger, mockObtenerContexto) = CrearMocksMinimos();
        var servicio = CrearServicio(
            mockAuditoria.Object,
            mockLogger.Object,
            mockObtenerContexto.Object,
            asignadorSecuencial: mockAsignador.Object,
            configuration: configuration);

        var nombre = await servicio.GenerarNombreArchivoAsync("Ventas");

        Assert.Contains("_000123", nombre);
    }

    [Fact]
    public async Task GenerarNombreArchivoAsync_ConConfiguracionDigitosInvalida_DeberiaUsarCuatroDigitosPorDefecto()
    {
        var configData = new Dictionary<string, string?> { ["Reportes:SecuencialDescargaDigitos"] = "abc" };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(configData!).Build();

        var mockAsignador = new Mock<IAsignadorSecuencialDescargaServicio>();
        mockAsignador
            .Setup(a => a.ObtenerSiguienteSecuencialAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(99);

        var (mockAuditoria, mockLogger, mockObtenerContexto) = CrearMocksMinimos();
        var servicio = CrearServicio(
            mockAuditoria.Object,
            mockLogger.Object,
            mockObtenerContexto.Object,
            asignadorSecuencial: mockAsignador.Object,
            configuration: configuration);

        var nombre = await servicio.GenerarNombreArchivoAsync("Ventas");

        Assert.Contains("_0099", nombre);
    }

    [Fact]
    public async Task GenerarNombreArchivoAsync_ConConfiguracionDigitosMenorATres_DeberiaUsarCuatroDigitosPorDefecto()
    {
        var configData = new Dictionary<string, string?> { ["Reportes:SecuencialDescargaDigitos"] = "2" };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(configData!).Build();

        var mockAsignador = new Mock<IAsignadorSecuencialDescargaServicio>();
        mockAsignador
            .Setup(a => a.ObtenerSiguienteSecuencialAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var (mockAuditoria, mockLogger, mockObtenerContexto) = CrearMocksMinimos();
        var servicio = CrearServicio(
            mockAuditoria.Object,
            mockLogger.Object,
            mockObtenerContexto.Object,
            asignadorSecuencial: mockAsignador.Object,
            configuration: configuration);

        var nombre = await servicio.GenerarNombreArchivoAsync("Ventas");

        Assert.Contains("_0001", nombre);
    }

    [Fact]
    public async Task GenerarNombreArchivoAsync_ConConfiguracionDigitosMayorAOcho_DeberiaUsarCuatroDigitosPorDefecto()
    {
        var configData = new Dictionary<string, string?> { ["Reportes:SecuencialDescargaDigitos"] = "9" };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(configData!).Build();

        var mockAsignador = new Mock<IAsignadorSecuencialDescargaServicio>();
        mockAsignador
            .Setup(a => a.ObtenerSiguienteSecuencialAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(100);

        var (mockAuditoria, mockLogger, mockObtenerContexto) = CrearMocksMinimos();
        var servicio = CrearServicio(
            mockAuditoria.Object,
            mockLogger.Object,
            mockObtenerContexto.Object,
            asignadorSecuencial: mockAsignador.Object,
            configuration: configuration);

        var nombre = await servicio.GenerarNombreArchivoAsync("Ventas");

        Assert.Contains("_0100", nombre);
    }

    [Fact]
    public async Task GenerarNombreArchivoAsync_ConNombreSponsorNulo_DeberiaUsarGeneral()
    {
        var mockAsignador = new Mock<IAsignadorSecuencialDescargaServicio>();
        mockAsignador
            .Setup(a => a.ObtenerSiguienteSecuencialAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var (mockAuditoria, mockLogger, mockObtenerContexto) = CrearMocksMinimos();
        var servicio = CrearServicio(
            mockAuditoria.Object,
            mockLogger.Object,
            mockObtenerContexto.Object,
            asignadorSecuencial: mockAsignador.Object);

        var nombre = await servicio.GenerarNombreArchivoAsync("Ventas", null);

        Assert.Contains("General", nombre);
    }

    [Fact]
    public async Task RegistrarConsultaAsync_CuandoObtenerPerfilLanzaOperationCanceledException_DeberiaAsignarPerfilNullSinLoguearWarning()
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
            .ThrowsAsync(new OperationCanceledException());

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
            l => l.Warning(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>()),
            Times.Never);
    }

    [Fact]
    public async Task GenerarNombreArchivoAsync_ConUsuarioSoloCaracteresInvalidos_DeberiaUsarAnon()
    {
        var mockAsignador = new Mock<IAsignadorSecuencialDescargaServicio>();
        mockAsignador
            .Setup(a => a.ObtenerSiguienteSecuencialAsync(
                It.IsAny<string>(),
                "anon",
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var httpContext = new DefaultHttpContext();
        var identity = new ClaimsIdentity();
        identity.AddClaim(new Claim(ClaimTypes.Name, "><|?*"));
        httpContext.User = new ClaimsPrincipal(identity);

        var httpAccessor = new Mock<IHttpContextAccessor>();
        httpAccessor.Setup(h => h.HttpContext).Returns(httpContext);

        var mockObtenerContexto = new Mock<IObtenerContextoHttpParaAuditoria>();
        mockObtenerContexto.Setup(c => c.ObtenerUsuarioAuditoria(It.IsAny<ClaimsPrincipal?>()))
            .Returns("><|?*");

        var (mockAuditoria, mockLogger, _) = CrearMocksMinimos();
        var servicio = CrearServicio(
            mockAuditoria.Object,
            mockLogger.Object,
            mockObtenerContexto.Object,
            httpAccessor.Object,
            asignadorSecuencial: mockAsignador.Object);

        var nombre = await servicio.GenerarNombreArchivoAsync("Ventas");

        Assert.NotNull(nombre);
        Assert.Contains("anon", nombre);
    }

    [Fact]
    public async Task RegistrarAsync_CuandoAuditoriaLanzaExcepcion_DeberiaLoguearConTipoReporteYSubreporte()
    {
        var (mockAuditoria, mockLogger, mockObtenerContexto) = CrearMocksMinimos();
        mockAuditoria.Setup(a => a.RegistrarEventoAsync(It.IsAny<ReporteEvento>()))
            .ThrowsAsync(new InvalidOperationException("Error de auditoría"));

        var servicio = CrearServicio(mockAuditoria.Object, mockLogger.Object, mockObtenerContexto.Object);
        var request = new RegistrarAuditoriaExportacionRequest(
            "Alertas",
            "Reventas",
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
                It.Is<Dictionary<string, string>>(d =>
                    d.ContainsKey("TipoReporte") && d["TipoReporte"] == "Alertas" &&
                    d.ContainsKey("Subreporte") && d["Subreporte"] == "Reventas")),
            Times.Once);
    }
}
