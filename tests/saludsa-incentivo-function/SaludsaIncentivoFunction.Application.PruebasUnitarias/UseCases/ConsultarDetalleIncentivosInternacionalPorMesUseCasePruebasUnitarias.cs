using Moq;
using SaludSa.IncentivoFunction.Application.Puertos;
using SaludSa.IncentivoFunction.Application.UseCases;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Domain.Puertos;

namespace SaludsaIncentivoFunction.Application.PruebasUnitarias.UseCases;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarDetalleIncentivosInternacionalPorMesUseCase"/>.
/// </summary>
public class ConsultarDetalleIncentivosInternacionalPorMesUseCasePruebasUnitarias
{
    private readonly Mock<IVentasInternacionalConsultaPort> _mockPort;
    private readonly ConsultarDetalleIncentivosInternacionalPorMesUseCase _casoDeUso;

    public ConsultarDetalleIncentivosInternacionalPorMesUseCasePruebasUnitarias()
    {
        _mockPort = new Mock<IVentasInternacionalConsultaPort>();
        _casoDeUso = new ConsultarDetalleIncentivosInternacionalPorMesUseCase(_mockPort.Object);
    }

    [Fact]
    public void Constructor_ConPortNulo_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarDetalleIncentivosInternacionalPorMesUseCase(null!));
        Assert.Equal("port", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_DeberiaDelegarEnConsultarDetalleInternacionalPorMesAsync()
    {
        var filtro = new FiltroVentasResumen(
            Guid.NewGuid(),
            new DateTime(2025, 10, 1),
            new DateTime(2026, 1, 1),
            null,
            null,
            null,
            null,
            null);

        var esperado = new List<DetalleIncentivosInternacionalPorMesInfo>
        {
            new()
            {
                Anio = 2025,
                Mes = 10,
                IdVendedor = Guid.NewGuid(),
                PuntosGanados = 2,
                PuntosCobradosMesesAnteriores = 0,
                TotalPuntos = 2,
                TotalPuntosDigitalizados = 2,
                IdLugaresConcatenados = null,
                NumeroVendedores = null
            }
        };

        _mockPort
            .Setup(p => p.ConsultarDetalleInternacionalPorMesAsync(It.IsAny<FiltroVentasResumen>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(esperado);

        var resultado = (await _casoDeUso.EjecutarAsync(filtro, CancellationToken.None)).ToList();

        Assert.Single(resultado);
        Assert.Equal(2025, resultado[0].Anio);
        Assert.Equal(10, resultado[0].Mes);
        Assert.Equal(esperado[0].IdVendedor, resultado[0].IdVendedor);
        _mockPort.Verify(
            p => p.ConsultarDetalleInternacionalPorMesAsync(filtro, It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
