using Microsoft.Extensions.Logging;
using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarAlertasDevolucionesCasoDeUso"/>.
/// </summary>
public class ConsultarAlertasDevolucionesCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IAlertasRepositorio> _mockRepositorio;
    private readonly Mock<ILogger<ConsultarAlertasDevolucionesCasoDeUso>> _mockLogger;
    private readonly ConsultarAlertasDevolucionesCasoDeUso _casoDeUso;

    public ConsultarAlertasDevolucionesCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IAlertasRepositorio>();
        _mockLogger = new Mock<ILogger<ConsultarAlertasDevolucionesCasoDeUso>>();
        _casoDeUso = new ConsultarAlertasDevolucionesCasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarAlertasDevolucionesCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarAlertasDevolucionesCasoDeUso(_mockRepositorio.Object, null!));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var request = CrearRequestValido();
        var datos = CrearDatosDevoluciones();
        const int totalRegistros = 10;
        const int pagina = 1;
        const int tamanoPagina = 25;

        _mockLogger.Setup(l => l.IsEnabled(LogLevel.Information)).Returns(true);

        _mockRepositorio
            .Setup(r => r.ConsultarDevolucionesAsync(
                It.IsAny<ReporteAlertasDevolucionesConsultaRequest>(),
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
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaRetornarRespuestaCompleta()
    {
        var request = CrearRequestValido();
        var datos = CrearDatosDevoluciones();

        _mockLogger.Setup(l => l.IsEnabled(LogLevel.Information)).Returns(true);

        _mockRepositorio
            .Setup(r => r.ConsultarDevolucionesParaExportarAsync(
                It.IsAny<ReporteAlertasDevolucionesExportarRequest>(),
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
        var request = new ReporteAlertasDevolucionesConsultaRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: "",
            FechaDesde: "01/02/2024");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(request));
    }

    [Fact]
    public async Task EjecutarAsync_ConFechaHastaNull_DeberiaLanzarArgumentException()
    {
        var request = new ReporteAlertasDevolucionesConsultaRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: null!,
            FechaDesde: "01/02/2024");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(request));
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaEnvolverEnInvalidOperationException()
    {
        var request = CrearRequestValido();
        var excepcion = new InvalidOperationException("Error de conexión");

        _mockLogger.Setup(l => l.IsEnabled(LogLevel.Information)).Returns(true);
        _mockLogger.Setup(l => l.IsEnabled(LogLevel.Error)).Returns(true);

        _mockRepositorio
            .Setup(r => r.ConsultarDevolucionesAsync(
                It.IsAny<ReporteAlertasDevolucionesConsultaRequest>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));

        Assert.Equal("Error al consultar Alertas Devoluciones", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);
    }

    private static ReporteAlertasDevolucionesConsultaRequest CrearRequestValido()
    {
        return new ReporteAlertasDevolucionesConsultaRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
    }

    private static List<ReporteAlertasDevolucionesItemDto> CrearDatosDevoluciones()
    {
        return
        [
            new ReporteAlertasDevolucionesItemDto
            {
                IdentificacionTitular = "1234567890",
                NombreTitular = "Test Usuario",
                ValoresDevueltos = 100.50m,
                Estado = "Devuelto",
                FechaCancelacion = "01/02/2024"
            }
        ];
    }
}
