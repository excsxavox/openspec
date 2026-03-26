using Microsoft.Extensions.Logging;
using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarAlertasReventasCasoDeUso"/>.
/// </summary>
public class ConsultarAlertasReventasCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IAlertasRepositorio> _mockRepositorio;
    private readonly Mock<ILogger<ConsultarAlertasReventasCasoDeUso>> _mockLogger;
    private readonly ConsultarAlertasReventasCasoDeUso _casoDeUso;

    public ConsultarAlertasReventasCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IAlertasRepositorio>();
        _mockLogger = new Mock<ILogger<ConsultarAlertasReventasCasoDeUso>>();
        _casoDeUso = new ConsultarAlertasReventasCasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarAlertasReventasCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarAlertasReventasCasoDeUso(_mockRepositorio.Object, null!));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var request = CrearRequestValido();
        var datos = CrearDatosReventas();
        const int totalRegistros = 30;
        const int pagina = 1;
        const int tamanoPagina = 25;

        _mockLogger.Setup(l => l.IsEnabled(LogLevel.Information)).Returns(true);

        _mockRepositorio
            .Setup(r => r.ConsultarReventasAsync(
                It.IsAny<ReporteAlertasReventasConsultaRequest>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime>(),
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
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaRetornarRespuestaCompleta()
    {
        var request = CrearRequestValido();
        var datos = CrearDatosReventas();

        _mockLogger.Setup(l => l.IsEnabled(LogLevel.Information)).Returns(true);

        _mockRepositorio
            .Setup(r => r.ConsultarReventasParaExportarAsync(
                It.IsAny<ReporteAlertasReventasExportarRequest>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(datos);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Equal(datos, resultado.Datos);
        Assert.Equal(datos.Count, resultado.TotalRegistros);
    }

    [Fact]
    public async Task EjecutarAsync_ConFechaHastaVacia_DeberiaLanzarArgumentException()
    {
        var request = new ReporteAlertasReventasConsultaRequest(
            TipoReporte: TipoReporteAlertas.Reventas,
            FechaHasta: "",
            FechaDesde: "01/02/2024");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(request));
    }

    [Fact]
    public async Task EjecutarAsync_ConFechaHastaNull_DeberiaLanzarArgumentException()
    {
        var request = new ReporteAlertasReventasConsultaRequest(
            TipoReporte: TipoReporteAlertas.Reventas,
            FechaHasta: null!,
            FechaDesde: "01/02/2024");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(request));
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaEnvolverEnInvalidOperationException()
    {
        var request = CrearRequestValido();
        var excepcion = new InvalidOperationException("Error de base de datos");

        _mockLogger.Setup(l => l.IsEnabled(LogLevel.Information)).Returns(true);
        _mockLogger.Setup(l => l.IsEnabled(LogLevel.Error)).Returns(true);

        _mockRepositorio
            .Setup(r => r.ConsultarReventasAsync(
                It.IsAny<ReporteAlertasReventasConsultaRequest>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));

        Assert.Equal("Error al consultar Alertas Re-ventas", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);
    }

    private static ReporteAlertasReventasConsultaRequest CrearRequestValido()
    {
        return new ReporteAlertasReventasConsultaRequest(
            TipoReporte: TipoReporteAlertas.Reventas,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
    }

    private static List<ReporteAlertasReventasItemDto> CrearDatosReventas()
    {
        return
        [
            new ReporteAlertasReventasItemDto
            {
                GrupoProducto = "Familia Protegida",
                Producto = "Producto Test",
                Plan = "Plan Test",
                IdentificacionTitular = "1234567890",
                NombreTitular = "Test Usuario"
            }
        ];
    }
}
