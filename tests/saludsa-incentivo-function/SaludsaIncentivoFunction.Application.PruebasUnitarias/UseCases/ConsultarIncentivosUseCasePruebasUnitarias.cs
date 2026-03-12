using Moq;
using SaludSa.IncentivoFunction.Application.UseCases;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Domain.Puertos;

namespace SaludSa.IncentivoFunction.Application.PruebasUnitarias.UseCases;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarIncentivosUseCase"/>.
/// </summary>
public class ConsultarIncentivosUseCasePruebasUnitarias
{
    private readonly Mock<IIncentivoPort> _mockIncentivoPort;
    private readonly ConsultarIncentivosUseCase _casoDeUso;

    public ConsultarIncentivosUseCasePruebasUnitarias()
    {
        _mockIncentivoPort = new Mock<IIncentivoPort>();
        _casoDeUso = new ConsultarIncentivosUseCase(_mockIncentivoPort.Object);
    }

    [Fact]
    public void Constructor_ConIncentivoPortNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIncentivosUseCase(null!));

        Assert.Equal("incentivoPort", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdCompaniaValido_DeberiaDelegarAlPortYRetornarResultado()
    {
        const int idCompania = 1;
        var incentivosEsperados = new List<IncentivoInfo>
        {
            new()
            {
                Id = 10,
                IdTipoIncentivo = 1,
                IdCompania = idCompania,
                Codigo = "INC-001",
                Descripcion = "Incentivo prueba",
                Activo = true,
                FechaCreacion = DateTime.UtcNow
            }
        };

        _mockIncentivoPort
            .Setup(p => p.ObtenerIncentivosActivosAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(incentivosEsperados);

        var resultado = await _casoDeUso.EjecutarAsync(idCompania);

        Assert.NotNull(resultado);
        var lista = resultado.ToList();
        Assert.Single(lista);
        Assert.Equal(10, lista[0].Id);
        Assert.Equal("INC-001", lista[0].Codigo);
        _mockIncentivoPort.Verify(
            p => p.ObtenerIncentivosActivosAsync(idCompania, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConPortQueRetornaVacio_DeberiaRetornarColeccionVacia()
    {
        const int idCompania = 2;
        _mockIncentivoPort
            .Setup(p => p.ObtenerIncentivosActivosAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<IncentivoInfo>());

        var resultado = await _casoDeUso.EjecutarAsync(idCompania);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ObtenerPorIdAsync_ConIdValidoYExistente_DeberiaRetornarIncentivo()
    {
        const int id = 5;
        var incentivoEsperado = new IncentivoInfo
        {
            Id = id,
            IdTipoIncentivo = 1,
            IdCompania = 1,
            Codigo = "INC-005",
            Descripcion = "Incentivo por id",
            Activo = true,
            FechaCreacion = DateTime.UtcNow
        };

        _mockIncentivoPort
            .Setup(p => p.ObtenerPorIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(incentivoEsperado);

        var resultado = await _casoDeUso.ObtenerPorIdAsync(id);

        Assert.NotNull(resultado);
        Assert.Equal(id, resultado.Id);
        Assert.Equal("INC-005", resultado.Codigo);
        _mockIncentivoPort.Verify(
            p => p.ObtenerPorIdAsync(id, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPorIdAsync_ConIdInexistente_DeberiaRetornarNull()
    {
        const int id = 99;
        _mockIncentivoPort
            .Setup(p => p.ObtenerPorIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IncentivoInfo?)null);

        var resultado = await _casoDeUso.ObtenerPorIdAsync(id);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_ConCancellationToken_DeberiaPasarTokenAlPort()
    {
        var cts = new CancellationTokenSource();
        _mockIncentivoPort
            .Setup(p => p.ObtenerIncentivosActivosAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<IncentivoInfo>());

        await _casoDeUso.EjecutarAsync(1, cts.Token);

        _mockIncentivoPort.Verify(
            p => p.ObtenerIncentivosActivosAsync(1, cts.Token),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConPortQueLanzaExcepcion_DeberiaPropagarla()
    {
        _mockIncentivoPort
            .Setup(p => p.ObtenerIncentivosActivosAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(1));
    }

    [Fact]
    public async Task ObtenerPorIdAsync_ConPortQueLanzaExcepcion_DeberiaPropagarla()
    {
        _mockIncentivoPort
            .Setup(p => p.ObtenerPorIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de BD"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.ObtenerPorIdAsync(5));
    }

    [Fact]
    public async Task EjecutarAsync_ConVariosIncentivos_DeberiaRetornarTodos()
    {
        const int idCompania = 1;
        var lista = new List<IncentivoInfo>
        {
            new() { Id = 1, IdCompania = idCompania, Codigo = "A", IdTipoIncentivo = 1, Activo = true, FechaCreacion = DateTime.UtcNow },
            new() { Id = 2, IdCompania = idCompania, Codigo = "B", IdTipoIncentivo = 1, Activo = true, FechaCreacion = DateTime.UtcNow }
        };
        _mockIncentivoPort
            .Setup(p => p.ObtenerIncentivosActivosAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(lista);

        var resultado = (await _casoDeUso.EjecutarAsync(idCompania)).ToList();

        Assert.Equal(2, resultado.Count);
        Assert.Equal("A", resultado[0].Codigo);
        Assert.Equal("B", resultado[1].Codigo);
    }
}
