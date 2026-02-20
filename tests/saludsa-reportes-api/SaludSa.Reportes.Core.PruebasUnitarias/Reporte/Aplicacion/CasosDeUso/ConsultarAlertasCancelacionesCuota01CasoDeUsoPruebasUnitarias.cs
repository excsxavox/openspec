using Microsoft.Extensions.Logging;
using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarAlertasCancelacionesCuota01CasoDeUso"/>.
/// </summary>
public class ConsultarAlertasCancelacionesCuota01CasoDeUsoPruebasUnitarias
{
    private readonly Mock<IAlertasRepositorio> _mockRepositorio;
    private readonly Mock<ILogger<ConsultarAlertasCancelacionesCuota01CasoDeUso>> _mockLogger;
    private readonly ConsultarAlertasCancelacionesCuota01CasoDeUso _casoDeUso;

    public ConsultarAlertasCancelacionesCuota01CasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IAlertasRepositorio>();
        _mockLogger = new Mock<ILogger<ConsultarAlertasCancelacionesCuota01CasoDeUso>>();
        _casoDeUso = new ConsultarAlertasCancelacionesCuota01CasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaCrearInstancia()
    {
        var casoDeUso = new ConsultarAlertasCancelacionesCuota01CasoDeUso(
            _mockRepositorio.Object,
            _mockLogger.Object);

        Assert.NotNull(casoDeUso);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarAlertasCancelacionesCuota01CasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarAlertasCancelacionesCuota01CasoDeUso(_mockRepositorio.Object, null!));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var request = CrearRequestValido();
        var datos = CrearDatosCancelacionesCuota01();
        const int totalRegistros = 20;
        const int pagina = 1;
        const int tamanoPagina = 25;

        _mockLogger.Setup(l => l.IsEnabled(LogLevel.Information)).Returns(true);

        _mockRepositorio
            .Setup(r => r.ConsultarCancelacionesCuota01Async(
                It.IsAny<ReporteAlertasCancelacionesCuota01ConsultaRequest>(),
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
        var datos = CrearDatosCancelacionesCuota01();

        _mockLogger.Setup(l => l.IsEnabled(LogLevel.Information)).Returns(true);

        _mockRepositorio
            .Setup(r => r.ConsultarCancelacionesCuota01ParaExportarAsync(
                It.IsAny<ReporteAlertasCancelacionesCuota01ExportarRequest>(),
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
        var request = new ReporteAlertasCancelacionesCuota01ConsultaRequest(
            TipoReporte: TipoReporteAlertas.CancelacionesCuota01,
            FechaHasta: "",
            FechaDesde: "01/02/2024");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(request));
    }

    [Fact]
    public async Task EjecutarAsync_ConFechaHastaNull_DeberiaLanzarArgumentException()
    {
        var request = new ReporteAlertasCancelacionesCuota01ConsultaRequest(
            TipoReporte: TipoReporteAlertas.CancelacionesCuota01,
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
            .Setup(r => r.ConsultarCancelacionesCuota01Async(
                It.IsAny<ReporteAlertasCancelacionesCuota01ConsultaRequest>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));

        Assert.Equal("Error al consultar Alertas Cancelaciones Cuota 0-1", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);
    }

    private static ReporteAlertasCancelacionesCuota01ConsultaRequest CrearRequestValido()
    {
        return new ReporteAlertasCancelacionesCuota01ConsultaRequest(
            TipoReporte: TipoReporteAlertas.CancelacionesCuota01,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
    }

    private static List<ReporteAlertasCancelacionesCuota01ItemDto> CrearDatosCancelacionesCuota01()
    {
        return
        [
            new ReporteAlertasCancelacionesCuota01ItemDto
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
