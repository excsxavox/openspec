using Moq;
using SaludSa.IncentivoFunction.Application.UseCases;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Domain.Puertos;

namespace SaludSa.IncentivoFunction.Application.PruebasUnitarias.UseCases;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarVentasResumenHunterUseCase"/>.
/// </summary>
public class ConsultarVentasResumenHunterUseCasePruebasUnitarias
{
    private readonly Mock<IVentasHunterConsultaPort> _mockPort;
    private readonly ConsultarVentasResumenHunterUseCase _casoDeUso;

    public ConsultarVentasResumenHunterUseCasePruebasUnitarias()
    {
        _mockPort = new Mock<IVentasHunterConsultaPort>();
        _casoDeUso = new ConsultarVentasResumenHunterUseCase(_mockPort.Object);
    }

    [Fact]
    public void Constructor_ConPortNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarVentasResumenHunterUseCase(null!));

        Assert.Equal("port", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConFiltroValido_DeberiaDelegarAlPortYRetornarResultado()
    {
        var idCompania = Guid.NewGuid();
        var idVendedor = Guid.NewGuid();
        var filtro = new FiltroVentasResumen(
            idCompania,
            new DateTime(2025, 1, 1),
            new DateTime(2025, 12, 31));
        var resumenEsperado = new List<VentaResumenHunterInfo>
        {
            new()
            {
                IdVendedor = idVendedor,
                VentasTitularSolo = 3,
                VentasTitularFamilia = 7,
                TotalVentas = 10
            }
        };

        _mockPort
            .Setup(p => p.ConsultarResumenHunterAsync(filtro, It.IsAny<CancellationToken>()))
            .ReturnsAsync(resumenEsperado);

        var resultado = await _casoDeUso.EjecutarAsync(filtro);

        Assert.NotNull(resultado);
        var lista = resultado.ToList();
        Assert.Single(lista);
        Assert.Equal(idVendedor, lista[0].IdVendedor);
        Assert.Equal(3, lista[0].VentasTitularSolo);
        Assert.Equal(7, lista[0].VentasTitularFamilia);
        Assert.Equal(10, lista[0].TotalVentas);
        _mockPort.Verify(
            p => p.ConsultarResumenHunterAsync(filtro, It.IsAny<CancellationToken>()),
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
            .Setup(p => p.ConsultarResumenHunterAsync(It.IsAny<FiltroVentasResumen>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<VentaResumenHunterInfo>());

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
            .Setup(p => p.ConsultarResumenHunterAsync(It.IsAny<FiltroVentasResumen>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<VentaResumenHunterInfo>());

        await _casoDeUso.EjecutarAsync(filtro, cts.Token);

        _mockPort.Verify(
            p => p.ConsultarResumenHunterAsync(filtro, cts.Token),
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
            .Setup(p => p.ConsultarResumenHunterAsync(It.IsAny<FiltroVentasResumen>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de consulta Hunter"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(filtro));
    }

    [Fact]
    public async Task EjecutarAsync_ConVariosVendedores_DeberiaRetornarTodos()
    {
        var filtro = new FiltroVentasResumen(
            Guid.NewGuid(),
            new DateTime(2025, 1, 1),
            new DateTime(2025, 12, 31));
        var lista = new List<VentaResumenHunterInfo>
        {
            new()
            {
                IdVendedor = Guid.NewGuid(),
                VentasTitularSolo = 2,
                VentasTitularFamilia = 3,
                TotalVentas = 5
            },
            new()
            {
                IdVendedor = Guid.NewGuid(),
                VentasTitularSolo = 5,
                VentasTitularFamilia = 5,
                TotalVentas = 10
            }
        };
        _mockPort
            .Setup(p => p.ConsultarResumenHunterAsync(filtro, It.IsAny<CancellationToken>()))
            .ReturnsAsync(lista);

        var resultado = (await _casoDeUso.EjecutarAsync(filtro)).ToList();

        Assert.Equal(2, resultado.Count);
        Assert.Equal(5, resultado[0].TotalVentas);
        Assert.Equal(2, resultado[0].VentasTitularSolo);
        Assert.Equal(3, resultado[0].VentasTitularFamilia);
        Assert.Equal(10, resultado[1].TotalVentas);
        Assert.Equal(5, resultado[1].VentasTitularSolo);
        Assert.Equal(5, resultado[1].VentasTitularFamilia);
    }
}
