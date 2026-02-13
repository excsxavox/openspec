using Microsoft.AspNetCore.Mvc;
using Moq;
using Reportes.Api.Servicios;
using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Api.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="EjecutorConsultaReporteServicio"/>.
/// </summary>
public class EjecutorConsultaReporteServicioPruebasUnitarias
{
    private static EjecutorConsultaReporteServicio CrearServicio(
        ILoggerPort logger,
        IRegistradorAuditoriaExportacion registradorAuditoria)
    {
        return new EjecutorConsultaReporteServicio(logger, registradorAuditoria);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var mockRegistrador = new Mock<IRegistradorAuditoriaExportacion>();

        var servicio = CrearServicio(mockLogger.Object, mockRegistrador.Object);

        Assert.NotNull(servicio);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var mockRegistrador = new Mock<IRegistradorAuditoriaExportacion>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EjecutorConsultaReporteServicio(null!, mockRegistrador.Object));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConRegistradorAuditoriaNull_DeberiaLanzarArgumentNullException()
    {
        var mockLogger = new Mock<ILoggerPort>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EjecutorConsultaReporteServicio(mockLogger.Object, null!));

        Assert.Equal("registradorAuditoria", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConConsultaExitosaPaginada_DeberiaRetornarOkConDatosPaginados()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var mockRegistrador = new Mock<IRegistradorAuditoriaExportacion>();
        var request = new { Filtro = "valor" };
        var datosEsperados = new List<ItemPrueba> { new ItemPrueba(1, "A") };
        var respuestaRepositorio = RespuestaConsultaRepositorio<ItemPrueba>.ConPaginacion(datosEsperados, 10, 1, 5);

        var servicio = CrearServicio(mockLogger.Object, mockRegistrador.Object);

        var resultado = await servicio.EjecutarAsync(
            request,
            (r, p, t, ct) => Task.FromResult(respuestaRepositorio),
            "ReportePrueba",
            "TipoReporte",
            1,
            5,
            CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(okResult.Value);
        mockRegistrador.Verify(
            r => r.RegistrarConsultaAsync(
                "TipoReporte",
                null,
                request,
                10,
                "Exitoso",
                null,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConConsultaExitosaSinPaginacion_DeberiaRetornarOkConLista()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var mockRegistrador = new Mock<IRegistradorAuditoriaExportacion>();
        var request = new { Filtro = "valor" };
        var datosEsperados = new List<ItemPrueba> { new ItemPrueba(1, "A"), new ItemPrueba(2, "B") };
        var respuestaRepositorio = RespuestaConsultaRepositorio<ItemPrueba>.SinPaginacion(datosEsperados);

        var servicio = CrearServicio(mockLogger.Object, mockRegistrador.Object);

        var resultado = await servicio.EjecutarAsync(
            request,
            (r, p, t, ct) => Task.FromResult(respuestaRepositorio),
            "ReportePrueba",
            "TipoReporte",
            null,
            null,
            CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(okResult.Value);
        mockRegistrador.Verify(
            r => r.RegistrarConsultaAsync(
                "TipoReporte",
                null,
                request,
                2,
                "Exitoso",
                null,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoConsultaLanzaArgumentException_DeberiaRetornarBadRequest()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var mockRegistrador = new Mock<IRegistradorAuditoriaExportacion>();
        var request = new { Filtro = "invalido" };
        const string mensajeError = "Filtro no válido";

        var servicio = CrearServicio(mockLogger.Object, mockRegistrador.Object);

        var resultado = await servicio.EjecutarAsync<object, ItemPrueba>(
            request,
            (r, p, t, ct) => throw new ArgumentException(mensajeError),
            "ReportePrueba",
            "TipoReporte",
            null,
            null,
            CancellationToken.None);

        var badRequestResult = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequestResult.Value);
        Assert.Equal(400, badRequestResult.StatusCode);
        mockRegistrador.Verify(
            r => r.RegistrarConsultaAsync(
                "TipoReporte",
                null,
                request,
                null,
                "ValidacionFallida",
                mensajeError,
                It.IsAny<CancellationToken>()),
            Times.Once);
        mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(s => s.Contains("ReportePrueba")),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Error") && d["Error"] == mensajeError)),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoConsultaLanzaException_DeberiaRetornarInternalServerError()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var mockRegistrador = new Mock<IRegistradorAuditoriaExportacion>();
        var request = new { Filtro = "valor" };
        const string mensajeError = "Error de base de datos";

        var servicio = CrearServicio(mockLogger.Object, mockRegistrador.Object);

        var resultado = await servicio.EjecutarAsync<object, ItemPrueba>(
            request,
            (r, p, t, ct) => throw new InvalidOperationException(mensajeError),
            "ReportePrueba",
            "TipoReporte",
            null,
            null,
            CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, objectResult.StatusCode);
        Assert.NotNull(objectResult.Value);
        mockRegistrador.Verify(
            r => r.RegistrarConsultaAsync(
                "TipoReporte",
                null,
                request,
                null,
                "Error",
                mensajeError,
                It.IsAny<CancellationToken>()),
            Times.Once);
        mockLogger.Verify(
            l => l.Error(It.Is<string>(s => s.Contains("ReportePrueba")), It.IsAny<InvalidOperationException>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaPasarParametrosAConsulta()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var mockRegistrador = new Mock<IRegistradorAuditoriaExportacion>();
        var request = new { Id = 42 };
        int? paginaRecibida = null;
        int? tamanoPaginaRecibido = null;

        var servicio = CrearServicio(mockLogger.Object, mockRegistrador.Object);

        await servicio.EjecutarAsync(
            request,
            (r, p, t, ct) =>
            {
                paginaRecibida = p;
                tamanoPaginaRecibido = t;
                return Task.FromResult(RespuestaConsultaRepositorio<ItemPrueba>.SinPaginacion(new List<ItemPrueba>()));
            },
            "Reporte",
            "Tipo",
            2,
            20,
            CancellationToken.None);

        Assert.Equal(2, paginaRecibida);
        Assert.Equal(20, tamanoPaginaRecibido);
    }

    private sealed record ItemPrueba(int Id, string Nombre);
}
