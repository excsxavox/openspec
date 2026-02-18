using Moq;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Servicios;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="AsignadorSecuencialDescargaServicio"/>.
/// </summary>
public class AsignadorSecuencialDescargaServicioPruebasUnitarias
{
    private readonly Mock<IDescargaReporteRepositorio> _mockRepositorio;
    private readonly AsignadorSecuencialDescargaServicio _servicio;

    public AsignadorSecuencialDescargaServicioPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IDescargaReporteRepositorio>();
        _servicio = new AsignadorSecuencialDescargaServicio(_mockRepositorio.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new AsignadorSecuencialDescargaServicio(null!));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        var servicio = new AsignadorSecuencialDescargaServicio(_mockRepositorio.Object);

        Assert.NotNull(servicio);
    }

    [Fact]
    public async Task ObtenerSiguienteSecuencialAsync_DeberiaDelegarAlRepositorioYRetornarResultado()
    {
        const string tipoReporte = "Ventas";
        const string usuario = "usuario@test.com";
        const int secuencialEsperado = 5;

        _mockRepositorio
            .Setup(r => r.AsignarSiguienteSecuencialAsync(
                tipoReporte,
                usuario,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(secuencialEsperado);

        var resultado = await _servicio.ObtenerSiguienteSecuencialAsync(tipoReporte, usuario);

        Assert.Equal(secuencialEsperado, resultado);
        _mockRepositorio.Verify(
            r => r.AsignarSiguienteSecuencialAsync(
                tipoReporte,
                usuario,
                null,
                null,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerSiguienteSecuencialAsync_ConFechasFiltro_DeberiaPasarlasAlRepositorio()
    {
        const string tipoReporte = "Totales";
        const string usuario = "admin@test.com";
        var fechaDesde = new DateTime(2024, 1, 1);
        var fechaHasta = new DateTime(2024, 12, 31);
        const int secuencialEsperado = 10;

        _mockRepositorio
            .Setup(r => r.AsignarSiguienteSecuencialAsync(
                tipoReporte,
                usuario,
                fechaDesde,
                fechaHasta,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(secuencialEsperado);

        var resultado = await _servicio.ObtenerSiguienteSecuencialAsync(
            tipoReporte,
            usuario,
            fechaDesde,
            fechaHasta);

        Assert.Equal(secuencialEsperado, resultado);
        _mockRepositorio.Verify(
            r => r.AsignarSiguienteSecuencialAsync(
                tipoReporte,
                usuario,
                fechaDesde,
                fechaHasta,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerSiguienteSecuencialAsync_ConCancellationToken_DeberiaPasarloAlRepositorio()
    {
        var cts = new CancellationTokenSource();
        var token = cts.Token;
        const string tipoReporte = "Cancelaciones";
        const string usuario = "user@test.com";

        _mockRepositorio
            .Setup(r => r.AsignarSiguienteSecuencialAsync(
                tipoReporte,
                usuario,
                null,
                null,
                token))
            .ReturnsAsync(1);

        await _servicio.ObtenerSiguienteSecuencialAsync(tipoReporte, usuario, null, null, token);

        _mockRepositorio.Verify(
            r => r.AsignarSiguienteSecuencialAsync(
                tipoReporte,
                usuario,
                null,
                null,
                token),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerSiguienteSecuencialAsync_CuandoRepositorioRetornaCero_DeberiaRetornarCero()
    {
        _mockRepositorio
            .Setup(r => r.AsignarSiguienteSecuencialAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        var resultado = await _servicio.ObtenerSiguienteSecuencialAsync("NuevoTipo", "usuario");

        Assert.Equal(0, resultado);
    }

    [Fact]
    public async Task ObtenerSiguienteSecuencialAsync_ConExcepcionDelRepositorio_DeberiaPropagarla()
    {
        _mockRepositorio
            .Setup(r => r.AsignarSiguienteSecuencialAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _servicio.ObtenerSiguienteSecuencialAsync("Tipo", "usuario"));

        Assert.Equal("Error de conexión", ex.Message);
    }
}
