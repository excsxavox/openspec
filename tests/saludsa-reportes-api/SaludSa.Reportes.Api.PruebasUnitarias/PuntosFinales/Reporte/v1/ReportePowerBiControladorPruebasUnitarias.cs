using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Moq;
using Reportes.Api.PuntosFinales.Reporte.v1;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Api.PruebasUnitarias.PuntosFinales.Reporte.v1;

/// <summary>
/// Pruebas unitarias para <see cref="ReportePowerBiControlador"/>.
/// </summary>
public class ReportePowerBiControladorPruebasUnitarias
{
    private readonly Mock<IPowerBiEmbedServicio> _mockServicio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IWebHostEnvironment> _mockEntorno;
    private readonly ObtenerEmbedTokenPowerBiCasoDeUso _casoDeUso;
    private readonly ReportePowerBiControlador _controlador;

    public ReportePowerBiControladorPruebasUnitarias()
    {
        _mockServicio = new Mock<IPowerBiEmbedServicio>();
        _mockLogger   = new Mock<ILoggerPort>();
        _mockEntorno  = new Mock<IWebHostEnvironment>();
        _mockEntorno.Setup(e => e.EnvironmentName).Returns(Environments.Production);
        _casoDeUso   = new ObtenerEmbedTokenPowerBiCasoDeUso(_mockServicio.Object);
        _controlador = new ReportePowerBiControlador(_casoDeUso, _mockLogger.Object, _mockEntorno.Object);
        _controlador.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
    }

    // ─── Constructor ──────────────────────────────────────────────────────────

    [Fact]
    public void Constructor_ConCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReportePowerBiControlador(null!, _mockLogger.Object, _mockEntorno.Object));

        Assert.Equal("casoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReportePowerBiControlador(_casoDeUso, null!, _mockEntorno.Object));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConEntornoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReportePowerBiControlador(_casoDeUso, _mockLogger.Object, null!));

        Assert.Equal("entorno", ex.ParamName);
    }

    // ─── ObtenerEmbedToken ────────────────────────────────────────────────────

    [Fact]
    public async Task ObtenerEmbedToken_ConClaveValida_DeberiaRetornar200ConData()
    {
        var expiracion = DateTime.UtcNow.AddHours(1);
        var dto = new PowerBiEmbedDto
        {
            EmbedUrl   = "https://app.powerbi.com/reportEmbed?reportId=9b469aad",
            EmbedToken = "H4sIAAAAAAAA_token",
            ReportId   = "9b469aad-8d53-49a1-bc07-edee2decb7d4",
            Expiration = expiracion
        };
        _mockServicio
            .Setup(s => s.ObtenerEmbedAsync("ven_indicadores", It.IsAny<CancellationToken>()))
            .ReturnsAsync(dto);

        var resultado = await _controlador.ObtenerEmbedToken("ven_indicadores", CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi<PowerBiEmbedDto>>(ok.Value);
        Assert.Equal(200, respuesta.Resultado.Codigo);
        Assert.NotNull(respuesta.Data);
        Assert.Equal(dto.EmbedUrl, respuesta.Data.EmbedUrl);
        Assert.Equal(dto.EmbedToken, respuesta.Data.EmbedToken);
        Assert.Equal(dto.ReportId, respuesta.Data.ReportId);
    }

    [Fact]
    public async Task ObtenerEmbedToken_ConClaveVacia_DeberiaRetornar400()
    {
        var resultado = await _controlador.ObtenerEmbedToken("", CancellationToken.None);

        var bad = Assert.IsType<BadRequestObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi<PowerBiEmbedDto>>(bad.Value);
        Assert.Equal(400, respuesta.Resultado.Codigo);
    }

    [Fact]
    public async Task ObtenerEmbedToken_ConEspaciosBlancos_DeberiaRetornar400()
    {
        var resultado = await _controlador.ObtenerEmbedToken("   ", CancellationToken.None);

        var bad = Assert.IsType<BadRequestObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi<PowerBiEmbedDto>>(bad.Value);
        Assert.Equal(400, respuesta.Resultado.Codigo);
    }

    [Fact]
    public async Task ObtenerEmbedToken_CuandoReporteNoExiste_DeberiaRetornar404()
    {
        _mockServicio
            .Setup(s => s.ObtenerEmbedAsync("clave_invalida", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new KeyNotFoundException("Reporte 'clave_invalida' no encontrado."));

        var resultado = await _controlador.ObtenerEmbedToken("clave_invalida", CancellationToken.None);

        var notFound = Assert.IsType<NotFoundObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi<PowerBiEmbedDto>>(notFound.Value);
        Assert.Equal(404, respuesta.Resultado.Codigo);
        Assert.Contains("clave_invalida", respuesta.Resultado.Mensaje);
    }

    [Fact]
    public async Task ObtenerEmbedToken_CuandoOcurreExcepcionGeneral_EnProduccion_DeberiaRetornar500ConMensajeGenerico()
    {
        _mockServicio
            .Setup(s => s.ObtenerEmbedAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Error de conectividad con Power BI."));

        var resultado = await _controlador.ObtenerEmbedToken("ven_indicadores", CancellationToken.None);

        var error = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, error.StatusCode);
        var respuesta = Assert.IsType<RespuestaApi<PowerBiEmbedDto>>(error.Value);
        Assert.Equal(500, respuesta.Resultado.Codigo);
        Assert.Contains("Service Principal", respuesta.Resultado.Mensaje);
    }

    [Fact]
    public async Task ObtenerEmbedToken_CuandoOcurreExcepcionGeneral_EnDevelopment_DeberiaIncluirMensajeDeExcepcion()
    {
        var mockDev = new Mock<IWebHostEnvironment>();
        mockDev.Setup(e => e.EnvironmentName).Returns(Environments.Development);
        var controlador = new ReportePowerBiControlador(_casoDeUso, _mockLogger.Object, mockDev.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        _mockServicio
            .Setup(s => s.ObtenerEmbedAsync("grc_indicadores", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Detalle MSAL o Power BI"));

        var resultado = await controlador.ObtenerEmbedToken("grc_indicadores", CancellationToken.None);

        var error = Assert.IsType<ObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi<PowerBiEmbedDto>>(error.Value);
        Assert.Contains("Detalle MSAL", respuesta.Resultado.Mensaje);
    }

    [Fact]
    public async Task ObtenerEmbedToken_DeberiaConvertirClaveAMinusculas()
    {
        var dto = new PowerBiEmbedDto { EmbedUrl = "url", EmbedToken = "token", ReportId = "id" };
        _mockServicio
            .Setup(s => s.ObtenerEmbedAsync("ven_indicadores", It.IsAny<CancellationToken>()))
            .ReturnsAsync(dto);

        var resultado = await _controlador.ObtenerEmbedToken("VEN_INDICADORES", CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultado);
        _mockServicio.Verify(
            s => s.ObtenerEmbedAsync("ven_indicadores", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerEmbedToken_DeberiaEliminarEspaciosAlrededorDeLaClave()
    {
        var dto = new PowerBiEmbedDto { EmbedUrl = "url" };
        _mockServicio
            .Setup(s => s.ObtenerEmbedAsync("adm_indicadores", It.IsAny<CancellationToken>()))
            .ReturnsAsync(dto);

        var resultado = await _controlador.ObtenerEmbedToken("  adm_indicadores  ", CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultado);
        _mockServicio.Verify(
            s => s.ObtenerEmbedAsync("adm_indicadores", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData("adm_indicadores")]
    [InlineData("grc_indicadores")]
    [InlineData("ven_indicadores")]
    public async Task ObtenerEmbedToken_ConCualquierClaveValida_DeberiaInvocarCasoDeUso(string clave)
    {
        _mockServicio
            .Setup(s => s.ObtenerEmbedAsync(clave, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PowerBiEmbedDto { EmbedUrl = "url", EmbedToken = "token", ReportId = clave });

        var resultado = await _controlador.ObtenerEmbedToken(clave, CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultado);
        _mockServicio.Verify(s => s.ObtenerEmbedAsync(clave, It.IsAny<CancellationToken>()), Times.Once);
    }

    // ─── VerReporte (HTML) ───────────────────────────────────────────────────

    [Fact]
    public async Task VerReporte_ConClaveValida_GeneraHtmlConValoresDelDto()
    {
        var dto = new PowerBiEmbedDto
        {
            EmbedUrl = "https://url.embed/report",
            EmbedToken = "token123",
            ReportId = "id-123"
        };
        _mockServicio
            .Setup(s => s.ObtenerEmbedAsync("ven_indicadores", It.IsAny<CancellationToken>()))
            .ReturnsAsync(dto);

        _controlador.ControllerContext.HttpContext.Request.Scheme = "https";
        _controlador.ControllerContext.HttpContext.Request.Host = new HostString("example.com");

        var resultado = await _controlador.VerReporte("ven_indicadores", CancellationToken.None);
        var content = Assert.IsType<ContentResult>(resultado);
        Assert.Equal("text/html", content.ContentType);
        Assert.Contains("https://cdn.jsdelivr.net/npm/powerbi-client", content.Content);
        Assert.Contains(dto.EmbedUrl, content.Content);
        Assert.Contains(dto.EmbedToken, content.Content);
        Assert.Contains(dto.ReportId, content.Content);
    }
}
