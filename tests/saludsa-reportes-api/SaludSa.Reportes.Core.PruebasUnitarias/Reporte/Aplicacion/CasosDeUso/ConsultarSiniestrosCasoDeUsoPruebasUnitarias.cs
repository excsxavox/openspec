using Moq;
using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarSiniestrosCasoDeUso"/>.
/// </summary>
public class ConsultarSiniestrosCasoDeUsoPruebasUnitarias
{
    private readonly Mock<ISiniestrosRepositorio> _mockRepositorio;
    private readonly Mock<ILogger<ConsultarSiniestrosCasoDeUso>> _mockLogger;
    private readonly ConsultarSiniestrosCasoDeUso _casoDeUso;

    public ConsultarSiniestrosCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<ISiniestrosRepositorio>();
        _mockLogger = new Mock<ILogger<ConsultarSiniestrosCasoDeUso>>();
        _casoDeUso = new ConsultarSiniestrosCasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarSiniestrosCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarSiniestrosCasoDeUso(_mockRepositorio.Object, null!));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var request = CrearRequestValido();
        var datos = CrearDatosSiniestros();
        const int totalRegistros = 100;
        const int pagina = 1;
        const int tamanoPagina = 25;

        _mockRepositorio
            .Setup(r => r.ConsultarSiniestrosAsync(
                It.IsAny<ReporteSiniestrosConsultaRequest>(),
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
        var datos = CrearDatosSiniestros();

        _mockRepositorio
            .Setup(r => r.ConsultarSiniestrosParaExportarAsync(
                It.IsAny<ReporteSiniestrosExportarRequest>(),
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
        var request = new ReporteSiniestrosConsultaRequest(
            FechaHasta: "",
            FechaDesde: "01/02/2024");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));
    }

    [Fact]
    public async Task EjecutarAsync_ConFechaHastaNull_DeberiaLanzarArgumentException()
    {
        var request = new ReporteSiniestrosConsultaRequest(
            FechaHasta: null!,
            FechaDesde: "01/02/2024");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));
    }

    [Fact]
    public async Task EjecutarAsync_ConIdentificacionTitularInvalida_LongitudIncorrecta_DeberiaLanzarArgumentException()
    {
        var request = new ReporteSiniestrosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            IdentificacionTitular: "12345"); // Solo 5 caracteres, debe ser 10

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));
    }

    [Fact]
    public async Task EjecutarAsync_ConIdentificacionTitularInvalida_NoNumerica_DeberiaLanzarArgumentException()
    {
        var request = new ReporteSiniestrosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            IdentificacionTitular: "ABCDEFGHIJ"); // No numérica

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));
    }

    [Fact]
    public async Task EjecutarAsync_ConIdentificacionTitularValida_DeberiaEjecutarCorrectamente()
    {
        var request = new ReporteSiniestrosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            IdentificacionTitular: "1234567890"); // 10 caracteres numéricos

        var datos = CrearDatosSiniestros();
        const int totalRegistros = 100;

        _mockRepositorio
            .Setup(r => r.ConsultarSiniestrosAsync(
                It.IsAny<ReporteSiniestrosConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((datos, totalRegistros));

        var resultado = await _casoDeUso.EjecutarAsync(request, 1, 25);

        Assert.NotNull(resultado);
        Assert.Equal(datos, resultado.Datos);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaEnvolverEnInvalidOperationException()
    {
        var request = CrearRequestValido();
        var excepcion = new InvalidOperationException("Error de base de datos");

        _mockLogger.Setup(l => l.IsEnabled(LogLevel.Error)).Returns(true);

        _mockRepositorio
            .Setup(r => r.ConsultarSiniestrosAsync(
                It.IsAny<ReporteSiniestrosConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));

        Assert.Contains("Error al consultar el reporte de siniestros", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);
    }

    [Fact]
    public async Task EjecutarAsync_ConCancellationTokenCancelado_DeberiaLanzarOperationCanceledException()
    {
        var request = CrearRequestValido();
        var cancellationToken = new CancellationToken(true);

        _mockRepositorio
            .Setup(r => r.ConsultarSiniestrosAsync(
                It.IsAny<ReporteSiniestrosConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25, cancellationToken));

        Assert.Contains("Error al consultar el reporte de siniestros", ex.Message);
        Assert.IsType<OperationCanceledException>(ex.InnerException);
    }

    private static ReporteSiniestrosConsultaRequest CrearRequestValido()
    {
        return new ReporteSiniestrosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
    }

    private static List<ReporteSiniestrosItemDto> CrearDatosSiniestros()
    {
        return
        [
            new ReporteSiniestrosItemDto(
                NumeroSiniestro: "SIN-001",
                Sponsor: "Sponsor Test",
                Poliza: "POL-001",
                GrupoProducto: "Grupo Test",
                Producto: "Producto Test",
                Plan: "Plan Test",
                ProvinciaSiniestro: "Provincia Test",
                CiudadSiniestro: "Ciudad Test",
                NumeroCertificado: "CERT-001",
                IdentificacionTitular: "1234567890",
                NombreTitular: "Test Usuario",
                FechaNotificacionSiniestro: "01/02/2024",
                FechaSiniestro: "01/02/2024",
                TipoCobertura: "Tipo Test",
                Cobertura: "Cobertura Test",
                Diagnostico: "Diagnóstico Test",
                NumeroLiquidacion: "LIQ-001",
                FechaEntregaDocumentos: "01/02/2024",
                ValorSiniestro: 1000.00m,
                ValorDeducible: 100.00m,
                ValorAPagar: 900.00m,
                ValorPagado: 900.00m,
                ValorPendientePago: 0.00m,
                EstadoSiniestro: "Activo",
                FechaUltimoPago: "01/02/2024",
                NumDiasAseguradora: 10,
                IdentificacionContratante: "0987654321",
                NombreContratante: "Contratante Test",
                IdEstadoSiniestro: "1",
                FechaIngresoReclamo: "01/02/2024")
        ];
    }
}
