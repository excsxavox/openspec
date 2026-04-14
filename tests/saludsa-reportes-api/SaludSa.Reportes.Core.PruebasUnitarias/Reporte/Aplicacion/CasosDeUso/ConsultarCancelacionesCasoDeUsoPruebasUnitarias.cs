using Moq;
using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarCancelacionesCasoDeUso"/>.
/// </summary>
public class ConsultarCancelacionesCasoDeUsoPruebasUnitarias
{
    private readonly Mock<ICancelacionRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConsultarCancelacionesCasoDeUso _casoDeUso;

    public ConsultarCancelacionesCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<ICancelacionRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ConsultarCancelacionesCasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarCancelacionesCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarCancelacionesCasoDeUso(_mockRepositorio.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var request = CrearRequestValido();
        var datos = CrearDatosCancelaciones();
        const int totalRegistros = 100;
        const int pagina = 1;
        const int tamanoPagina = 25;

        _mockRepositorio
            .Setup(r => r.ConsultarCancelacionesAsync(
                It.IsAny<ReporteCancelacionesFiltrosRequest>(),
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
        var datos = CrearDatosCancelaciones();

        _mockRepositorio
            .Setup(r => r.ConsultarCancelacionesParaExportarAsync(
                It.IsAny<ReporteCancelacionesFiltrosRequest>(),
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
        var request = new ReporteCancelacionesFiltrosRequest(
            FechaHasta: "",
            FechaDesde: "01/02/2024");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));
    }

    [Fact]
    public async Task EjecutarAsync_ConFechaHastaNull_DeberiaLanzarArgumentException()
    {
        var request = new ReporteCancelacionesFiltrosRequest(
            FechaHasta: null!,
            FechaDesde: "01/02/2024");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaRegistrarErrorYLanzar()
    {
        var request = CrearRequestValido();
        var excepcion = new InvalidOperationException("Error de base de datos");

        _mockRepositorio
            .Setup(r => r.ConsultarCancelacionesAsync(
                It.IsAny<ReporteCancelacionesFiltrosRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));

        Assert.Equal(excepcion, ex.InnerException);
        _mockLogger.Verify(
            l => l.Error(
                "Error al consultar cancelaciones",
                excepcion,
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConCancellationTokenCancelado_DeberiaLanzarOperationCanceledException()
    {
        var request = CrearRequestValido();
        var cancellationToken = new CancellationToken(true);

        _mockRepositorio
            .Setup(r => r.ConsultarCancelacionesAsync(
                It.IsAny<ReporteCancelacionesFiltrosRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        // El caso de uso hace throw; directamente, así que propaga OperationCanceledException
        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25, cancellationToken));
    }

    private static ReporteCancelacionesFiltrosRequest CrearRequestValido()
    {
        return new ReporteCancelacionesFiltrosRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
    }

    private static List<ReporteCancelacionesItemDto> CrearDatosCancelaciones()
    {
        return
        [
            new ReporteCancelacionesItemDto
            {
                ResponsableCancelacion = "Ejecutivo Test",
                Sponsor = "Sponsor Test",
                CmpNombreGrupoProducto = "Grupo Test",
                CmpProducto = "Producto Test",
                CmpPlanProducto = "Plan Test",
                NumeroCertificado = "CERT-001",
                IdentificacionTitular = "1234567890",
                NombreTitular = "Test Usuario",
                FechaRegistro = "01/02/2024",
                MotivoCancelacion = "Motivo Test"
            }
        ];
    }
}
