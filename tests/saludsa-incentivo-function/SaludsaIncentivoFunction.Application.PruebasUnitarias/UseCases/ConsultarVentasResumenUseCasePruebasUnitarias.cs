using Moq;
using SaludSa.IncentivoFunction.Application.UseCases;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Domain.Puertos;

namespace SaludSa.IncentivoFunction.Application.PruebasUnitarias.UseCases;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarVentasResumenUseCase"/>.
/// </summary>
public class ConsultarVentasResumenUseCasePruebasUnitarias
{
    private readonly Mock<IVentasResumenConsultaPort> _mockPort;
    private readonly ConsultarVentasResumenUseCase _casoDeUso;

    public ConsultarVentasResumenUseCasePruebasUnitarias()
    {
        _mockPort = new Mock<IVentasResumenConsultaPort>();
        _casoDeUso = new ConsultarVentasResumenUseCase(_mockPort.Object);
    }

    [Fact]
    public void Constructor_ConPortNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarVentasResumenUseCase(null!));

        Assert.Equal("port", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConFiltroValido_DeberiaDelegarAlPortYRetornarResultado()
    {
        var filtro = new FiltroVentasResumen(
            Guid.NewGuid(),
            new DateTime(2025, 1, 1),
            new DateTime(2025, 12, 31));
        var resumenEsperado = new List<VentaResumenInfo>
        {
            new()
            {
                Anio = 2025,
                Mes = 1,
                IdVendedor = Guid.NewGuid(),
                TotalVentas = 10,
                IdLugaresConcatenados = "a,b"
            }
        };

        _mockPort
            .Setup(p => p.ConsultarResumenAsync(filtro, It.IsAny<CancellationToken>()))
            .ReturnsAsync(resumenEsperado);

        var resultado = await _casoDeUso.EjecutarAsync(filtro);

        Assert.NotNull(resultado);
        var lista = resultado.ToList();
        Assert.Single(lista);
        Assert.Equal(2025, lista[0].Anio);
        Assert.Equal(1, lista[0].Mes);
        Assert.Equal(10, lista[0].TotalVentas);
        _mockPort.Verify(
            p => p.ConsultarResumenAsync(filtro, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConPortQueRetornaVacio_DeberiaRetornarColeccionVacia()
    {
        var filtro = new FiltroVentasResumen(
            Guid.NewGuid(),
            new DateTime(2025, 6, 1),
            new DateTime(2025, 6, 30));
        _mockPort
            .Setup(p => p.ConsultarResumenAsync(It.IsAny<FiltroVentasResumen>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<VentaResumenInfo>());

        var resultado = await _casoDeUso.EjecutarAsync(filtro);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_ConCancellationToken_DeberiaPasarTokenAlPort()
    {
        var filtro = new FiltroVentasResumen(
            Guid.NewGuid(),
            new DateTime(2025, 1, 1),
            new DateTime(2025, 12, 31));
        var cts = new CancellationTokenSource();
        _mockPort
            .Setup(p => p.ConsultarResumenAsync(It.IsAny<FiltroVentasResumen>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<VentaResumenInfo>());

        await _casoDeUso.EjecutarAsync(filtro, cts.Token);

        _mockPort.Verify(
            p => p.ConsultarResumenAsync(filtro, cts.Token),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConPortQueLanzaExcepcion_DeberiaPropagarla()
    {
        var filtro = new FiltroVentasResumen(
            Guid.NewGuid(),
            new DateTime(2025, 1, 1),
            new DateTime(2025, 12, 31));
        _mockPort
            .Setup(p => p.ConsultarResumenAsync(It.IsAny<FiltroVentasResumen>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de consulta"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(filtro));
    }

    [Fact]
    public async Task EjecutarAsync_ConVariosRegistros_DeberiaRetornarTodos()
    {
        var filtro = new FiltroVentasResumen(
            Guid.NewGuid(),
            new DateTime(2025, 1, 1),
            new DateTime(2025, 12, 31));
        var lista = new List<VentaResumenInfo>
        {
            new() { Anio = 2025, Mes = 1, IdVendedor = Guid.NewGuid(), TotalVentas = 5 },
            new() { Anio = 2025, Mes = 2, IdVendedor = Guid.NewGuid(), TotalVentas = 10 }
        };
        _mockPort
            .Setup(p => p.ConsultarResumenAsync(filtro, It.IsAny<CancellationToken>()))
            .ReturnsAsync(lista);

        var resultado = (await _casoDeUso.EjecutarAsync(filtro)).ToList();

        Assert.Equal(2, resultado.Count);
        Assert.Equal(5, resultado[0].TotalVentas);
        Assert.Equal(10, resultado[1].TotalVentas);
    }
}
