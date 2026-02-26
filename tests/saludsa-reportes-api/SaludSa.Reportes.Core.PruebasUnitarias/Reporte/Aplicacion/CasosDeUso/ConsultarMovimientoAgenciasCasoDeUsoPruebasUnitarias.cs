using Moq;
using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarMovimientoAgenciasCasoDeUso"/>.
/// </summary>
public class ConsultarMovimientoAgenciasCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IMovimientoAgenciasRepositorio> _mockRepositorio;
    private readonly Mock<ILogger<ConsultarMovimientoAgenciasCasoDeUso>> _mockLogger;
    private readonly ConsultarMovimientoAgenciasCasoDeUso _casoDeUso;

    public ConsultarMovimientoAgenciasCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IMovimientoAgenciasRepositorio>();
        _mockLogger = new Mock<ILogger<ConsultarMovimientoAgenciasCasoDeUso>>();
        _casoDeUso = new ConsultarMovimientoAgenciasCasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarMovimientoAgenciasCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarMovimientoAgenciasCasoDeUso(_mockRepositorio.Object, null!));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var request = CrearRequestValido();
        var datos = CrearDatosMovimientoAgencias();
        const int totalRegistros = 100;
        const int pagina = 1;
        const int tamanoPagina = 25;

        _mockRepositorio
            .Setup(r => r.ConsultarMovimientoAgenciasAsync(
                It.IsAny<ReporteMovimientoAgenciasConsultaRequest>(),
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
        var datos = CrearDatosMovimientoAgencias();

        _mockRepositorio
            .Setup(r => r.ConsultarMovimientoAgenciasParaExportarAsync(
                It.IsAny<ReporteMovimientoAgenciasExportarRequest>(),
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
        var request = new ReporteMovimientoAgenciasConsultaRequest(
            FechaHasta: "",
            Sponsors: new List<string> { "SPONSOR-001" });

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));
    }

    [Fact]
    public async Task EjecutarAsync_ConFechaHastaNull_DeberiaLanzarArgumentException()
    {
        var request = new ReporteMovimientoAgenciasConsultaRequest(
            FechaHasta: null!,
            Sponsors: new List<string> { "SPONSOR-001" });

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));
    }

    [Fact]
    public async Task EjecutarAsync_ConSponsorsVacio_NoDeberiaLanzarExcepcion()
    {
        var request = new ReporteMovimientoAgenciasConsultaRequest(
            FechaHasta: "13/02/2024",
            Sponsors: new List<string>());

        _mockRepositorio
            .Setup(r => r.ConsultarMovimientoAgenciasAsync(
                It.IsAny<ReporteMovimientoAgenciasConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<ReporteMovimientoAgenciasItemDto>(), 0));

        var resultado = await _casoDeUso.EjecutarAsync(request, 1, 25);
        Assert.NotNull(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_ConSponsorsNull_NoDeberiaLanzarExcepcion()
    {
        var request = new ReporteMovimientoAgenciasConsultaRequest(
            FechaHasta: "13/02/2024",
            Sponsors: null!);

        _mockRepositorio
            .Setup(r => r.ConsultarMovimientoAgenciasAsync(
                It.IsAny<ReporteMovimientoAgenciasConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<ReporteMovimientoAgenciasItemDto>(), 0));

        var resultado = await _casoDeUso.EjecutarAsync(request, 1, 25);
        Assert.NotNull(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaEnvolverEnInvalidOperationException()
    {
        var request = CrearRequestValido();
        var excepcion = new InvalidOperationException("Error de base de datos");

        _mockLogger.Setup(l => l.IsEnabled(LogLevel.Error)).Returns(true);

        _mockRepositorio
            .Setup(r => r.ConsultarMovimientoAgenciasAsync(
                It.IsAny<ReporteMovimientoAgenciasConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));

        Assert.Contains("Error al consultar movimientos de agencias", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);
    }

    [Fact]
    public async Task EjecutarAsync_ConCancellationTokenCancelado_DeberiaLanzarOperationCanceledException()
    {
        var request = CrearRequestValido();
        var cancellationToken = new CancellationToken(true);

        _mockRepositorio
            .Setup(r => r.ConsultarMovimientoAgenciasAsync(
                It.IsAny<ReporteMovimientoAgenciasConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25, cancellationToken));

        Assert.Contains("Error al consultar movimientos de agencias", ex.Message);
        Assert.IsType<OperationCanceledException>(ex.InnerException);
    }

    private static ReporteMovimientoAgenciasConsultaRequest CrearRequestValido()
    {
        return new ReporteMovimientoAgenciasConsultaRequest(
            FechaHasta: "13/02/2024",
            Sponsors: new List<string> { "SPONSOR-001" });
    }

    private static List<ReporteMovimientoAgenciasItemDto> CrearDatosMovimientoAgencias()
    {
        return
        [
            new ReporteMovimientoAgenciasItemDto
            {
                Perfil = "Perfil Test",
                IdentificacionVendedor = "1234567890",
                NombreVendedor = "Usuario Test",
                Sucursal = "Sucursal Test",
                DiasEnSucursal = "10 DÍAS",
                FechasEnSucursal = "Del: 01/02/2024 al: 10/02/2024"
            }
        ];
    }
}
