using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarCuotasCobradasCasoDeUso"/>.
/// </summary>
public class ConsultarCuotasCobradasCasoDeUsoPruebasUnitarias
{
    private readonly Mock<ICuotasCobradasRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConsultarCuotasCobradasCasoDeUso _casoDeUso;

    public ConsultarCuotasCobradasCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<ICuotasCobradasRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ConsultarCuotasCobradasCasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarCuotasCobradasCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarCuotasCobradasCasoDeUso(_mockRepositorio.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var request = CrearRequestValido();
        var datos = CrearDatosCuotasCobradas();
        const int totalRegistros = 50;
        const int pagina = 1;
        const int tamanoPagina = 25;

        _mockRepositorio
            .Setup(r => r.ConsultarCuotasCobradasAsync(
                It.IsAny<ReporteCuotasCobradasConsultaRequest>(),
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
        var datos = CrearDatosCuotasCobradas();

        _mockRepositorio
            .Setup(r => r.ConsultarCuotasCobradasParaExportarAsync(
                It.IsAny<ReporteCuotasCobradasExportarRequest>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(datos);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Equal(datos, resultado.Datos);
        Assert.Equal(datos.Count, resultado.TotalRegistros);
        Assert.Null(resultado.Pagina);
        Assert.Null(resultado.TamanoPagina);
    }

    [Fact]
    public async Task EjecutarAsync_ConFechaHastaVacia_DeberiaLanzarArgumentException()
    {
        var request = new ReporteCuotasCobradasConsultaRequest(
            FechaHasta: "",
            FechaDesde: "01/02/2024");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(request));
    }

    [Fact]
    public async Task EjecutarAsync_ConFechaHastaNull_DeberiaLanzarArgumentException()
    {
        var request = new ReporteCuotasCobradasConsultaRequest(
            FechaHasta: null!,
            FechaDesde: "01/02/2024");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(request));
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRegistrarErrorYLanzar()
    {
        var request = CrearRequestValido();
        var excepcion = new InvalidOperationException("Error de base de datos");

        _mockRepositorio
            .Setup(r => r.ConsultarCuotasCobradasAsync(
                It.IsAny<ReporteCuotasCobradasConsultaRequest>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));

        Assert.Equal(excepcion, ex.InnerException);
        _mockLogger.Verify(
            l => l.Error(
                "Error al consultar Cuotas Cobradas",
                excepcion,
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    private static ReporteCuotasCobradasConsultaRequest CrearRequestValido()
    {
        return new ReporteCuotasCobradasConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
    }

    private static List<ReporteCuotasCobradasItemDto> CrearDatosCuotasCobradas()
    {
        return
        [
            new ReporteCuotasCobradasItemDto
            {
                FechaVenta = "01/02/2024",
                IdentificacionTitular = "1234567890",
                NombreTitular = "Test Usuario",
                CuotasCobradas = 3,
                Producto = "Producto Test",
                Plan = "Plan Test"
            }
        ];
    }
}
