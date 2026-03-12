using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerEmbedTokenPowerBiCasoDeUso"/>.
/// </summary>
public class ObtenerEmbedTokenPowerBiCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IPowerBiEmbedServicio> _mockServicio;
    private readonly ObtenerEmbedTokenPowerBiCasoDeUso _casoDeUso;

    public ObtenerEmbedTokenPowerBiCasoDeUsoPruebasUnitarias()
    {
        _mockServicio = new Mock<IPowerBiEmbedServicio>();
        _casoDeUso = new ObtenerEmbedTokenPowerBiCasoDeUso(_mockServicio.Object);
    }

    [Fact]
    public void Constructor_ConServicioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerEmbedTokenPowerBiCasoDeUso(null!));

        Assert.Equal("servicio", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConClaveValida_DeberiaRetornarDtoDelServicio()
    {
        var expiracion = DateTime.UtcNow.AddHours(1);
        var dto = new PowerBiEmbedDto
        {
            EmbedUrl   = "https://app.powerbi.com/reportEmbed?reportId=9b469aad",
            EmbedToken = "H4sIAAAAAAAA_token_embed",
            ReportId   = "9b469aad-8d53-49a1-bc07-edee2decb7d4",
            Expiration = expiracion
        };

        _mockServicio
            .Setup(s => s.ObtenerEmbedAsync("ven_indicadores", It.IsAny<CancellationToken>()))
            .ReturnsAsync(dto);

        var resultado = await _casoDeUso.EjecutarAsync("ven_indicadores");

        Assert.NotNull(resultado);
        Assert.Equal(dto.EmbedUrl, resultado.EmbedUrl);
        Assert.Equal(dto.EmbedToken, resultado.EmbedToken);
        Assert.Equal(dto.ReportId, resultado.ReportId);
        Assert.Equal(dto.Expiration, resultado.Expiration);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoServicioLanzaKeyNotFoundException_DeberiaPropagarExcepcion()
    {
        _mockServicio
            .Setup(s => s.ObtenerEmbedAsync("clave_invalida", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new KeyNotFoundException("Reporte 'clave_invalida' no encontrado."));

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _casoDeUso.EjecutarAsync("clave_invalida"));
    }

    [Fact]
    public async Task EjecutarAsync_DeberiaInvocarServicioConLaClaveCorrecta()
    {
        const string clave = "adm_indicadores";
        _mockServicio
            .Setup(s => s.ObtenerEmbedAsync(clave, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PowerBiEmbedDto());

        await _casoDeUso.EjecutarAsync(clave);

        _mockServicio.Verify(
            s => s.ObtenerEmbedAsync(clave, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_DeberiaPassarElTokenDeCancelacionAlServicio()
    {
        using var cts = new CancellationTokenSource();
        var token = cts.Token;

        _mockServicio
            .Setup(s => s.ObtenerEmbedAsync(It.IsAny<string>(), token))
            .ReturnsAsync(new PowerBiEmbedDto());

        await _casoDeUso.EjecutarAsync("grc_indicadores", token);

        _mockServicio.Verify(
            s => s.ObtenerEmbedAsync("grc_indicadores", token),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoServicioLanzaExcepcionGeneral_DeberiaPropagarla()
    {
        _mockServicio
            .Setup(s => s.ObtenerEmbedAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de configuración Power BI."));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync("ven_indicadores"));
    }

    // ─── GenerarPaginaHtml ────────────────────────────────────────────────────

    [Fact]
    public void GenerarPaginaHtml_ConDtoValido_DeberiaRetornarHtmlConValoresEncoded()
    {
        var dto = new PowerBiEmbedDto
        {
            EmbedUrl   = "https://app.powerbi.com/reportEmbed?reportId=test",
            EmbedToken = "token123",
            ReportId   = "id-abc"
        };

        var html = ObtenerEmbedTokenPowerBiCasoDeUso.GenerarPaginaHtml(dto);

        Assert.NotNull(html);
        Assert.Contains("<!DOCTYPE html>", html);
        Assert.Contains("https://cdn.jsdelivr.net/npm/powerbi-client", html);
        Assert.Contains(dto.EmbedUrl, html);
        Assert.Contains(dto.EmbedToken, html);
        Assert.Contains(dto.ReportId, html);
    }

    [Fact]
    public void GenerarPaginaHtml_ConValoresNulos_DeberiaRetornarHtmlSinLanzarExcepcion()
    {
        var dto = new PowerBiEmbedDto
        {
            EmbedUrl   = null,
            EmbedToken = null,
            ReportId   = null
        };

        var html = ObtenerEmbedTokenPowerBiCasoDeUso.GenerarPaginaHtml(dto);

        Assert.NotNull(html);
        Assert.Contains("<!DOCTYPE html>", html);
    }
}
