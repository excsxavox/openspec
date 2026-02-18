using Moq;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Servicios;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="GuardarRegistroDescargaServicio"/>.
/// </summary>
public class GuardarRegistroDescargaServicioPruebasUnitarias
{
    private readonly Mock<IDescargaReporteRepositorio> _mockRepositorio;
    private readonly GuardarRegistroDescargaServicio _servicio;

    public GuardarRegistroDescargaServicioPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IDescargaReporteRepositorio>();
        _servicio = new GuardarRegistroDescargaServicio(_mockRepositorio.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new GuardarRegistroDescargaServicio(null!));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        var servicio = new GuardarRegistroDescargaServicio(_mockRepositorio.Object);

        Assert.NotNull(servicio);
    }

    [Fact]
    public async Task GuardarRegistroAsync_DeberiaDelegarAlRepositorio()
    {
        const string tipoReporte = "Ventas";
        const string usuario = "usuario@test.com";
        const int secuencial = 5;

        _mockRepositorio
            .Setup(r => r.GuardarRegistroAsync(
                tipoReporte,
                usuario,
                secuencial,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await _servicio.GuardarRegistroAsync(tipoReporte, usuario, secuencial);

        _mockRepositorio.Verify(
            r => r.GuardarRegistroAsync(
                tipoReporte,
                usuario,
                secuencial,
                null,
                null,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GuardarRegistroAsync_ConFechasFiltro_DeberiaPasarlasAlRepositorio()
    {
        const string tipoReporte = "Totales";
        const string usuario = "admin@test.com";
        const int secuencial = 10;
        var fechaDesde = new DateTime(2024, 1, 1);
        var fechaHasta = new DateTime(2024, 12, 31);

        _mockRepositorio
            .Setup(r => r.GuardarRegistroAsync(
                tipoReporte,
                usuario,
                secuencial,
                fechaDesde,
                fechaHasta,
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await _servicio.GuardarRegistroAsync(
            tipoReporte,
            usuario,
            secuencial,
            fechaDesde,
            fechaHasta);

        _mockRepositorio.Verify(
            r => r.GuardarRegistroAsync(
                tipoReporte,
                usuario,
                secuencial,
                fechaDesde,
                fechaHasta,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GuardarRegistroAsync_ConCancellationToken_DeberiaPasarloAlRepositorio()
    {
        var cts = new CancellationTokenSource();
        var token = cts.Token;
        const string tipoReporte = "Cancelaciones";
        const string usuario = "user@test.com";
        const int secuencial = 1;

        _mockRepositorio
            .Setup(r => r.GuardarRegistroAsync(
                tipoReporte,
                usuario,
                secuencial,
                null,
                null,
                token))
            .Returns(Task.CompletedTask);

        await _servicio.GuardarRegistroAsync(tipoReporte, usuario, secuencial, null, null, token);

        _mockRepositorio.Verify(
            r => r.GuardarRegistroAsync(
                tipoReporte,
                usuario,
                secuencial,
                null,
                null,
                token),
            Times.Once);
    }

    [Fact]
    public async Task GuardarRegistroAsync_ConExcepcionDelRepositorio_DeberiaPropagarla()
    {
        _mockRepositorio
            .Setup(r => r.GuardarRegistroAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _servicio.GuardarRegistroAsync("Tipo", "usuario", 1));

        Assert.Equal("Error de conexión", ex.Message);
    }
}
