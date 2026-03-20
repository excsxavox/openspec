using Moq;
using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarVentasCasoDeUso"/>.
/// </summary>
public class ConsultarVentasCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IVentaRepositorio> _mockRepositorio;
    private readonly ConsultarVentasCasoDeUso _casoDeUso;

    public ConsultarVentasCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IVentaRepositorio>();
        _casoDeUso = new ConsultarVentasCasoDeUso(_mockRepositorio.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarVentasCasoDeUso(null!));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var request = CrearRequestValido();
        var datos = CrearDatosVentas();
        const int totalRegistros = 100;
        const int pagina = 1;
        const int tamanoPagina = 25;

        _mockRepositorio
            .Setup(r => r.ConsultarVentasAsync(
                It.IsAny<ReporteVentasConsultaRequest>(),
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
    public async Task EjecutarAsync_ConPaginacion_DeberiaIncluirFechaPrimerPagoPrimerPagoYNombrePlanNormalizadoEnItems()
    {
        var request = CrearRequestValido();
        var datos = CrearDatosVentas();
        const int totalRegistros = 50;
        const int pagina = 2;
        const int tamanoPagina = 10;

        _mockRepositorio
            .Setup(r => r.ConsultarVentasAsync(
                It.IsAny<ReporteVentasConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((datos, totalRegistros));

        var resultado = await _casoDeUso.EjecutarAsync(request, pagina, tamanoPagina);

        Assert.NotNull(resultado.Datos);
        var item = Assert.Single(resultado.Datos);
        Assert.Equal(new DateTime(2024, 2, 1, 0, 0, 0, DateTimeKind.Unspecified), item.FechaPrimerPago);
        Assert.Equal("Sí", item.PrimerPago);
        Assert.Equal("Plan Test", item.Plan);
        Assert.Equal("Plan Test", item.NombrePlanNormalizado);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaRetornarRespuestaCompleta()
    {
        var request = CrearRequestValido();
        var datos = CrearDatosVentas();

        _mockRepositorio
            .Setup(r => r.ConsultarVentasParaExportarAsync(
                It.IsAny<ReporteVentasExportarRequest>(),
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
        var request = new ReporteVentasConsultaRequest(
            FechaHasta: "",
            FechaDesde: "01/02/2024");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));
    }

    [Fact]
    public async Task EjecutarAsync_ConFechaHastaNull_DeberiaLanzarArgumentException()
    {
        var request = new ReporteVentasConsultaRequest(
            FechaHasta: null!,
            FechaDesde: "01/02/2024");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaLanzarErrorOperacionException()
    {
        var request = CrearRequestValido();
        var excepcion = new InvalidOperationException("Error de base de datos");

        _mockRepositorio
            .Setup(r => r.ConsultarVentasAsync(
                It.IsAny<ReporteVentasConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));

        Assert.Equal("Error al consultar ventas.", ex.Message);
        Assert.Same(excepcion, ex.InnerException);
    }

    [Fact]
    public async Task EjecutarAsync_ConCancellationTokenCancelado_DeberiaLanzarErrorOperacionExceptionConInnerOperationCanceled()
    {
        var request = CrearRequestValido();
        var cancellationToken = new CancellationToken(true);

        _mockRepositorio
            .Setup(r => r.ConsultarVentasAsync(
                It.IsAny<ReporteVentasConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25, cancellationToken));
        Assert.IsType<OperationCanceledException>(ex.InnerException);
    }

    private static ReporteVentasConsultaRequest CrearRequestValido()
    {
        return new ReporteVentasConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
    }

    private static List<ReporteVentasItemDto> CrearDatosVentas()
    {
        return
        [
            new ReporteVentasItemDto(
                Sucursal: "Sucursal Test",
                IdentificacionVendedor: "1234567890",
                NombreVendedor: "Vendedor Test",
                IdentificacionTitular: "0987654321",
                NombreTitular: "Titular Test",
                NumeroCertificado: "CERT-001",
                FechaPrimerPago: new DateTime(2024, 2, 1, 0, 0, 0, DateTimeKind.Unspecified),
                PrimerPago: "Sí",
                FormaPago: "Efectivo",
                TipoDeCuenta: "Ahorros",
                FechaVenta: "01/02/2024",
                TipoVenta: "Directa",
                Estado: "Activo",
                MontoPago: 100.00m,
                Plan: "Plan Test",
                NombrePlanNormalizado: "Plan Test")
        ];
    }
}
