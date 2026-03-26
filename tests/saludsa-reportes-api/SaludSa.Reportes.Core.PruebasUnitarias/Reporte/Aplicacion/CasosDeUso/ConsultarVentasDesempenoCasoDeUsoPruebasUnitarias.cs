using Moq;
using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarVentasDesempenoCasoDeUso"/>.
/// </summary>
public class ConsultarVentasDesempenoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IVentasDesempenoRepositorio> _mockRepositorio;
    private readonly Mock<ILogger<ConsultarVentasDesempenoCasoDeUso>> _mockLogger;
    private readonly ConsultarVentasDesempenoCasoDeUso _casoDeUso;

    public ConsultarVentasDesempenoCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IVentasDesempenoRepositorio>();
        _mockLogger = new Mock<ILogger<ConsultarVentasDesempenoCasoDeUso>>();
        _casoDeUso = new ConsultarVentasDesempenoCasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarVentasDesempenoCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarVentasDesempenoCasoDeUso(_mockRepositorio.Object, null!));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var request = CrearRequestValido();
        var datos = CrearDatosVentasDesempeno();
        const int totalRegistros = 100;
        const int pagina = 1;
        const int tamanoPagina = 25;

        _mockRepositorio
            .Setup(r => r.ConsultarVentasDesempenoAsync(
                It.IsAny<ReporteVentasDesempenoConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((datos, totalRegistros));

        var resultado = await _casoDeUso.EjecutarAsync(request, pagina, tamanoPagina);

        Assert.NotNull(resultado);
        Assert.Equal(datos, resultado.Datos);
        Assert.Equal(totalRegistros, resultado.TotalRegistros);
        Assert.Equal(pagina, resultado.Pagina);
        Assert.Equal(tamanoPagina, resultado.TamanoPagina);
        Assert.True(resultado.EsPaginada);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaRetornarRespuestaCompleta()
    {
        var request = CrearRequestValido();
        var datos = CrearDatosVentasDesempeno();

        _mockRepositorio
            .Setup(r => r.ConsultarVentasDesempenoParaExportarAsync(
                It.IsAny<ReporteVentasDesempenoExportarRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(datos);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Equal(datos, resultado.Datos);
        Assert.False(resultado.EsPaginada);
    }

    [Fact]
    public async Task EjecutarAsync_ConFechaHastaVacia_DeberiaLanzarArgumentException()
    {
        var request = new ReporteVentasDesempenoConsultaRequest(
            FechaHasta: "",
            FechaDesde: "01/02/2024");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));
    }

    [Fact]
    public async Task EjecutarAsync_ConFechaHastaNull_DeberiaLanzarArgumentException()
    {
        var request = new ReporteVentasDesempenoConsultaRequest(
            FechaHasta: null!,
            FechaDesde: "01/02/2024");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaEnvolverEnInvalidOperationException()
    {
        var request = CrearRequestValido();
        var excepcion = new InvalidOperationException("Error de base de datos");

        _mockLogger.Setup(l => l.IsEnabled(LogLevel.Error)).Returns(true);

        _mockRepositorio
            .Setup(r => r.ConsultarVentasDesempenoAsync(
                It.IsAny<ReporteVentasDesempenoConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));

        Assert.Contains("Error al consultar ventas y desempeno", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);
    }

    [Fact]
    public async Task EjecutarAsync_ConCancellationTokenCancelado_DeberiaLanzarOperationCanceledException()
    {
        var request = CrearRequestValido();
        var cancellationToken = new CancellationToken(true);

        _mockRepositorio
            .Setup(r => r.ConsultarVentasDesempenoAsync(
                It.IsAny<ReporteVentasDesempenoConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25, cancellationToken));

        Assert.Contains("Error al consultar ventas y desempeno", ex.Message);
        Assert.IsType<OperationCanceledException>(ex.InnerException);
    }

    private static ReporteVentasDesempenoConsultaRequest CrearRequestValido()
    {
        return new ReporteVentasDesempenoConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
    }

    private static List<ReporteVentasDesempenoItemDto> CrearDatosVentasDesempeno()
    {
        return
        [
            new ReporteVentasDesempenoItemDto
            {
                IdentificacionVendedor = "1234567890",
                NombreVendedor = "Vendedor Test",
                CargoVendedor = "Asesor",
                Vendidos = 10,
                Cobrados = 8,
                NoCobrados = 2,
                Anulados = 0,
                CobrosPeriodosAnteriores = 0
            }
        ];
    }
}
