using Microsoft.Extensions.Logging;
using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarTotalesCasoDeUso"/>.
/// </summary>
public class ConsultarTotalesCasoDeUsoPruebasUnitarias
{
    private readonly Mock<ITotalRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLoggerEventGrid;
    private readonly Mock<ILogger<ConsultarTotalesCasoDeUso>> _mockLogger;
    private readonly ConsultarTotalesCasoDeUso _casoDeUso;

    public ConsultarTotalesCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<ITotalRepositorio>();
        _mockLoggerEventGrid = new Mock<ILoggerPort>();
        _mockLogger = new Mock<ILogger<ConsultarTotalesCasoDeUso>>();
        _casoDeUso = new ConsultarTotalesCasoDeUso(_mockRepositorio.Object, _mockLoggerEventGrid.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarTotalesCasoDeUso(null!, _mockLoggerEventGrid.Object, _mockLogger.Object));

        Assert.Equal("totalRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerEventGridNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarTotalesCasoDeUso(_mockRepositorio.Object, null!, _mockLogger.Object));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarTotalesCasoDeUso(_mockRepositorio.Object, _mockLoggerEventGrid.Object, null!));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarRespuestaConPaginacion()
    {
        var request = CrearRequestValido();
        var datos = CrearDatosTotales();
        const int totalRegistros = 100;
        const int pagina = 1;
        const int tamanoPagina = 25;

        _mockRepositorio
            .Setup(r => r.ConsultarTotalesAsync(
                It.IsAny<ReporteTotalConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((datos, totalRegistros));

        var resultado = await _casoDeUso.EjecutarAsync(request, pagina, tamanoPagina);

        Assert.NotNull(resultado);
        Assert.Equal(datos, resultado.Datos);
        Assert.Equal(totalRegistros, resultado.Paginado.TotalRegistros);
        Assert.Equal(pagina, resultado.Paginado.PaginaActual);
        Assert.Equal(tamanoPagina, resultado.Paginado.TamanoPagina);
        Assert.Equal(4, resultado.Paginado.TotalPaginas); // 100/25 = 4
    }

    [Fact]
    public async Task EjecutarAsync_ConFechaHastaVacia_DeberiaLanzarArgumentException()
    {
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "",
            TipoFecha: TipoFecha.FechaVenta);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));
    }

    [Fact]
    public async Task EjecutarAsync_ConFechaHastaNull_DeberiaLanzarArgumentException()
    {
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: null!,
            TipoFecha: TipoFecha.FechaVenta);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaEnvolverEnInvalidOperationException()
    {
        var request = CrearRequestValido();
        var excepcion = new InvalidOperationException("Error de conexión");

        _mockRepositorio
            .Setup(r => r.ConsultarTotalesAsync(
                It.IsAny<ReporteTotalConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));

        Assert.Contains("Error al consultar Reporte Total", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);
    }

    private static ReporteTotalConsultaRequest CrearRequestValido()
    {
        return new ReporteTotalConsultaRequest(
            FechaHasta: "13/02/2024",
            TipoFecha: TipoFecha.FechaVenta,
            FechaDesde: "01/02/2024");
    }

    private static List<ReporteTotalItemDto> CrearDatosTotales()
    {
        return
        [
            new ReporteTotalItemDto
            {
                TipoIdentificacion = "C",
                Identificacion = "1234567890",
                NombresApellidos = "Test Usuario",
                NumeroCertificado = "CERT-001",
                Nacionalidad = "EC",
                CedulaEjecutivo = "0987654321",
                EjecutivoSponsor = "ejecutivo1",
                CargoEjecutivo = "Asesor",
                CuotasCobradas = 5,
                CuotasDevueltas = 0,
                FechaCoberturaDesde = "01/01/2024",
                FechaRealPrimerPago = "01/01/2024",
                FechaRealUltimoPago = "01/02/2024",
                Estado = "Activo",
                Citas = 0,
                Quejas = 0,
                FechaCoberturaHasta = "31/12/2024",
                FechaCancelacion = null,
                MotivoCancelacion = null,
                TipoVenta = "Directa",
                CedulaTitularPagador = "1234567890",
                TitularPagador = "Test Usuario",
                Producto = "Producto Test",
                PlanProducto = "Plan Test",
                FechaActivacionPlan = "01/01/2024",
                FechaDigitalizacion = null,
                ValoresDevueltos = null,
                UltimaFechaDevolucion = null
            }
        ];
    }
}
