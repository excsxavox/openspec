using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Reportes.Api.PuntosFinales.Reporte.v1;
using Reportes.Api.Servicios;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;
using Reportes.Aplicacion.Servicios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Api.PruebasUnitarias.PuntosFinales.Reporte.v1;

/// <summary>
/// Pruebas unitarias para <see cref="ReporteFacturacionControlador"/> (liquidación totales cabecera y reportes de facturación asociados).
/// </summary>
public class ReporteFacturacionControladorPruebasUnitarias
{
    private static ReporteFacturacionControlador CrearControlador(
        ILoggerPort logger,
        ReporteCasosDeUsoAgrupados casosDeUso,
        IEjecutorConsultaReporteServicio ejecutorConsulta)
    {
        var mockEjecutorExport = new Mock<IEjecutorExportacionReporteServicio>();
        var mockRegistrador = new Mock<IRegistradorAuditoriaExportacion>();
        mockRegistrador
            .Setup(r => r.RegistrarConsultaAsync(
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<object?>(),
                It.IsAny<int?>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var exportService = CrearExportServiceMinimo();
        var mockExportDetalleLiquidacion = new Mock<IExportarFacturacionDetalleLiquidacionServicio>();
        var mockObtenerSponsor = new Mock<IObtenerDatosSponsorParaReporteServicio>();
        mockObtenerSponsor
            .Setup(s => s.ObtenerNombreYLogoAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(("General", (byte[]?)null));
        var controlador = new ReporteFacturacionControlador(
            logger,
            casosDeUso,
            mockEjecutorExport.Object,
            ejecutorConsulta,
            mockRegistrador.Object,
            exportService,
            mockExportDetalleLiquidacion.Object,
            mockObtenerSponsor.Object);
        controlador.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
        return controlador;
    }

    private static ExportService CrearExportServiceMinimo()
    {
        var config = new ConfigurationBuilder().Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(config);
        var sp = services.BuildServiceProvider();
        return new ExportService(sp, config, null);
    }

    private static (ReporteFacturacionControlador Controlador, Mock<ILoggerPort> Logger) CrearControladorConEjecutorReal()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var mockRegistrador = new Mock<IRegistradorAuditoriaExportacion>();
        mockRegistrador
            .Setup(r => r.RegistrarConsultaAsync(
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<object?>(),
                It.IsAny<int?>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var ejecutorConsulta = new EjecutorConsultaReporteServicio(mockLogger.Object, mockRegistrador.Object);
        var casosDeUso = ReporteCasosDeUsoAgrupadosFabricaParaPruebasApi.Crear();
        var controlador = CrearControlador(mockLogger.Object, casosDeUso, ejecutorConsulta);
        return (controlador, mockLogger);
    }

    [Fact]
    public async Task ConsultarLiquidacionTotalesCabecera_ConFechaHastaVacia_DeberiaRetornarBadRequest()
    {
        var (controlador, mockLogger) = CrearControladorConEjecutorReal();
        var request = new LiquidacionTotalesCabeceraConsultaRequest("");

        var resultado = await controlador.ConsultarLiquidacionTotalesCabecera(request, null, null, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        mockLogger.Verify(l => l.Warning(
            It.Is<string>(s => s.Contains("Validación fallida", StringComparison.OrdinalIgnoreCase)),
            It.IsAny<Dictionary<string, string>>()), Times.Once);
    }

    [Fact]
    public async Task ConsultarLiquidacionTotalesCabecera_ConRequestValido_DeberiaRetornarOk()
    {
        var (controlador, _) = CrearControladorConEjecutorReal();
        var request = new LiquidacionTotalesCabeceraConsultaRequest("31/07/2024", "01/07/2024");

        var resultado = await controlador.ConsultarLiquidacionTotalesCabecera(request, 1, 10, CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultado);
    }

    [Fact]
    public async Task ConsultarPagosMensualesPrimerPagoDesglose_ConFechaHastaVacia_DeberiaRetornarBadRequest()
    {
        var (controlador, _) = CrearControladorConEjecutorReal();
        var request = new LiquidacionTotalesCabeceraConsultaRequest("");

        var resultado = await controlador.ConsultarPagosMensualesPrimerPagoDesglose(request, null, null, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    [Fact]
    public async Task ConsultarPagosMensualesPrimerPagoDesglose_ConRequestValido_DeberiaRetornarOk()
    {
        var (controlador, _) = CrearControladorConEjecutorReal();
        var request = new LiquidacionTotalesCabeceraConsultaRequest("31/07/2024");

        var resultado = await controlador.ConsultarPagosMensualesPrimerPagoDesglose(request, 1, 10, CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultado);
    }

    [Fact]
    public async Task ConsultarPagosMensualesSegundoPagoDesglose_ConFechaHastaVacia_DeberiaRetornarBadRequest()
    {
        var (controlador, _) = CrearControladorConEjecutorReal();
        var request = new LiquidacionTotalesCabeceraConsultaRequest("");

        var resultado = await controlador.ConsultarPagosMensualesSegundoPagoDesglose(request, null, null, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    [Fact]
    public async Task ConsultarPagosMensualesSegundoPagoDesglose_ConRequestValido_DeberiaRetornarOk()
    {
        var (controlador, _) = CrearControladorConEjecutorReal();
        var request = new LiquidacionTotalesCabeceraConsultaRequest("31/07/2024", "01/07/2024");

        var resultado = await controlador.ConsultarPagosMensualesSegundoPagoDesglose(request, null, null, CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultado);
    }

    [Fact]
    public async Task ConsultarCobrosNoRealizadosDesgloce_ConFechaHastaVacia_DeberiaRetornarBadRequest()
    {
        var (controlador, _) = CrearControladorConEjecutorReal();
        var request = new LiquidacionTotalesCabeceraConsultaRequest("");

        var resultado = await controlador.ConsultarCobrosNoRealizadosDesgloce(request, null, null, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    [Fact]
    public async Task ConsultarCobrosNoRealizadosDesgloce_ConRequestValido_DeberiaRetornarOk()
    {
        var (controlador, _) = CrearControladorConEjecutorReal();
        var request = new LiquidacionTotalesCabeceraConsultaRequest("15/07/2024");

        var resultado = await controlador.ConsultarCobrosNoRealizadosDesgloce(request, 1, 10, CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultado);
    }

    [Fact]
    public async Task ConsultarLiquidacionCabeceraSubDetalleDiario_ConFechaHastaVacia_DeberiaRetornarBadRequest()
    {
        var (controlador, _) = CrearControladorConEjecutorReal();
        var request = new LiquidacionTotalesCabeceraConsultaRequest("");

        var resultado = await controlador.ConsultarLiquidacionCabeceraSubDetalleDiario(request, null, null, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    [Fact]
    public async Task ConsultarLiquidacionCabeceraSubDetalleDiario_ConRequestValido_DeberiaRetornarOk()
    {
        var (controlador, _) = CrearControladorConEjecutorReal();
        var request = new LiquidacionTotalesCabeceraConsultaRequest("31/01/2025", "01/01/2025");

        var resultado = await controlador.ConsultarLiquidacionCabeceraSubDetalleDiario(request, 1, 10, CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultado);
    }

    [Fact]
    public async Task ConsultarTarifaPlanProductoComponentesPrimas_ConFechaHastaVacia_DeberiaRetornarBadRequest()
    {
        var (controlador, _) = CrearControladorConEjecutorReal();
        var request = new LiquidacionTotalesCabeceraConsultaRequest("");

        var resultado = await controlador.ConsultarTarifaPlanProductoComponentesPrimas(request, null, null, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    [Fact]
    public async Task ConsultarTarifaPlanProductoComponentesPrimas_ConRequestValido_DeberiaRetornarOk()
    {
        var (controlador, _) = CrearControladorConEjecutorReal();
        var request = new LiquidacionTotalesCabeceraConsultaRequest(
            "31/07/2024",
            "01/07/2024",
            null,
            ["156"],
            ["42"],
            null);

        var resultado = await controlador.ConsultarTarifaPlanProductoComponentesPrimas(request, 1, 10, CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultado);
    }

    [Fact]
    public async Task ConsultarLiquidacionTotalesPrima_ConFechaHastaVacia_DeberiaRetornarBadRequest()
    {
        var (controlador, _) = CrearControladorConEjecutorReal();
        var request = new LiquidacionTotalesCabeceraConsultaRequest("");

        var resultado = await controlador.ConsultarLiquidacionTotalesPrima(request, null, null, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    [Fact]
    public async Task ConsultarLiquidacionTotalesPrima_ConRequestValido_DeberiaRetornarOk()
    {
        var (controlador, _) = CrearControladorConEjecutorReal();
        var request = new LiquidacionTotalesCabeceraConsultaRequest(
            "31/07/2024",
            "01/07/2024",
            null,
            null,
            ["8"],
            null);

        var resultado = await controlador.ConsultarLiquidacionTotalesPrima(request, 1, 10, CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultado);
    }

    [Fact]
    public async Task ConsultarLiquidacionTotalesCabecera_ConEjecutorMockeado_DeberiaDelegarConTipoReporteCorrecto()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var casosDeUso = ReporteCasosDeUsoAgrupadosFabricaParaPruebasApi.Crear();
        var mockEjecutorConsulta = new Mock<IEjecutorConsultaReporteServicio>();
        var respuestaEsperada = new OkObjectResult(new object());
        mockEjecutorConsulta.Setup(e => e.EjecutarAsync(
                It.IsAny<LiquidacionTotalesCabeceraConsultaRequest>(),
                It.IsAny<Func<LiquidacionTotalesCabeceraConsultaRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<LiquidacionTotalesCabeceraItemDto>>>>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaEsperada);

        var controlador = CrearControlador(mockLogger.Object, casosDeUso, mockEjecutorConsulta.Object);
        var request = new LiquidacionTotalesCabeceraConsultaRequest("31/07/2024");

        var resultado = await controlador.ConsultarLiquidacionTotalesCabecera(request, 2, 20, CancellationToken.None);

        Assert.Same(respuestaEsperada, resultado);
        mockEjecutorConsulta.Verify(e => e.EjecutarAsync(
            It.Is<LiquidacionTotalesCabeceraConsultaRequest>(r => r.FechaHasta == "31/07/2024"),
            It.IsAny<Func<LiquidacionTotalesCabeceraConsultaRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<LiquidacionTotalesCabeceraItemDto>>>>(),
            "Reporte de Liquidación Totales Cabecera",
            "LiquidacionTotalesCabecera",
            2,
            20,
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
