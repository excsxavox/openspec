using Moq;
using SaludSa.IncentivoFunction.Application.Puertos;
using SaludSa.IncentivoFunction.Application.UseCases;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Domain.Puertos;

namespace SaludSa.IncentivoFunction.Application.PruebasUnitarias.UseCases;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarDetalleIncentivosInternacionalPorPersonaUseCase"/>.
/// </summary>
public class ConsultarDetalleIncentivosInternacionalPorPersonaUseCasePruebasUnitarias
{
    private readonly Mock<IConsultarDetalleIncentivosInternacionalPorPlanUseCase> _mockPorPlan;
    private readonly Mock<IVentasEquipoZonificacionConsultaPort> _mockEquipo;
    private readonly ConsultarDetalleIncentivosInternacionalPorPersonaUseCase _casoDeUso;

    public ConsultarDetalleIncentivosInternacionalPorPersonaUseCasePruebasUnitarias()
    {
        _mockPorPlan = new Mock<IConsultarDetalleIncentivosInternacionalPorPlanUseCase>();
        _mockEquipo = new Mock<IVentasEquipoZonificacionConsultaPort>();
        _mockEquipo
            .Setup(p => p.ObtenerIdsLugaresDondeUsuarioEsGerenteEnPeriodoAsync(
                It.IsAny<FiltroVentasResumen>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Guid>());
        _casoDeUso = new ConsultarDetalleIncentivosInternacionalPorPersonaUseCase(
            _mockPorPlan.Object,
            _mockEquipo.Object);
    }

    [Fact]
    public async Task EjecutarAsync_ConDosVendedoresEnFiltro_DeberiaLanzarArgumentException()
    {
        var filtro = new FiltroVentasResumen(
            Guid.NewGuid(),
            new DateTime(2025, 1, 1),
            new DateTime(2025, 2, 1),
            idsVendedores: new[] { Guid.NewGuid(), Guid.NewGuid() });

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(filtro));

        Assert.Contains(ConsultarDetalleIncentivosInternacionalPorPersonaUseCase.MensajeVariosVendedores, ex.Message, StringComparison.Ordinal);
        _mockPorPlan.Verify(
            p => p.EjecutarAsync(It.IsAny<FiltroVentasResumen>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_ConDosGerentesEnFiltro_DeberiaLanzarArgumentException()
    {
        var filtro = new FiltroVentasResumen(
            Guid.NewGuid(),
            new DateTime(2025, 1, 1),
            new DateTime(2025, 2, 1),
            idsGerentes: new[] { Guid.NewGuid(), Guid.NewGuid() });

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(filtro));

        Assert.Contains(ConsultarDetalleIncentivosInternacionalPorPersonaUseCase.MensajeVariosGerentes, ex.Message, StringComparison.Ordinal);
        _mockPorPlan.Verify(
            p => p.EjecutarAsync(It.IsAny<FiltroVentasResumen>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_ConUnVendedorYDosPlanes_DeberiaAgruparYSumarTotales()
    {
        var idCompania = Guid.NewGuid();
        var idV = Guid.NewGuid();
        var filtro = new FiltroVentasResumen(
            idCompania,
            new DateTime(2025, 1, 1),
            new DateTime(2025, 2, 1),
            idsVendedores: new[] { idV });

        var filasPorPlan = new List<DetalleIncentivosInternacionalPorPlanInfo>
        {
            new()
            {
                IdVendedor = idV,
                IdPlan = 1,
                VentasMesActualCobradas = 2,
                VentasMesesAnterioresCobradas = 0,
                VentasCobradasDigitalizadas = 1,
                PuntosGanadosVentas = 5,
                PuntosGanadosUpgrades = 0,
                PuntosGanadosPlan = 5,
                TotalPuntosDigitalizadosPlan = 3
            },
            new()
            {
                IdVendedor = idV,
                IdPlan = 2,
                VentasMesActualCobradas = 1,
                VentasMesesAnterioresCobradas = 1,
                VentasCobradasDigitalizadas = 2,
                PuntosGanadosVentas = 10,
                PuntosGanadosUpgrades = 0,
                PuntosGanadosPlan = 10,
                TotalPuntosDigitalizadosPlan = 7
            }
        };

        _mockPorPlan
            .Setup(p => p.EjecutarAsync(filtro, It.IsAny<CancellationToken>()))
            .ReturnsAsync(filasPorPlan);

        var resultado = (await _casoDeUso.EjecutarAsync(filtro)).ToList();

        Assert.Single(resultado);
        Assert.Equal(idV, resultado[0].IdVendedor);
        Assert.Equal(15, resultado[0].TotalPuntosGanados);
        Assert.Equal(10, resultado[0].TotalPuntosDigitalizados);
        Assert.Null(resultado[0].NumeroVendedores);
        Assert.Equal(2, resultado[0].DetallePorPlan.Count);
        Assert.Empty(resultado[0].ReferenciasCatalogoInternacional);
        Assert.Empty(resultado[0].DetallePorPlanVentasLugaresGerencia);
        _mockEquipo.Verify(
            p => p.ContarComisionadosEquipoPorGerenteAsync(It.IsAny<FiltroVentasResumen>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_ConGerenteUnId_DeberiaConsultarVentasPropiasComoComisionaYLugaresGerencia()
    {
        var idCompania = Guid.NewGuid();
        var idGerente = Guid.NewGuid();
        var idLugar = Guid.NewGuid();
        var filtro = new FiltroVentasResumen(
            idCompania,
            new DateTime(2025, 1, 1),
            new DateTime(2025, 2, 1),
            idsGerentes: new[] { idGerente },
            codigoPerfil: "GERENTE");

        FiltroVentasResumen? capturadoPropio = null;
        FiltroVentasResumen? capturadoAgencia = null;

        _mockEquipo
            .Setup(p => p.ObtenerIdsLugaresDondeUsuarioEsGerenteEnPeriodoAsync(filtro, idGerente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { idLugar });

        _mockEquipo
            .Setup(p => p.ContarComisionadosEquipoPorGerenteAsync(filtro, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, int> { { idGerente, 3 } });

        _mockPorPlan
            .Setup(p => p.EjecutarAsync(It.IsAny<FiltroVentasResumen>(), It.IsAny<CancellationToken>()))
            .Returns<FiltroVentasResumen, CancellationToken>((f, _) =>
            {
                if (f.IdsVendedores is { Count: 1 } && f.IdsVendedores[0] == idGerente && string.Equals(f.CodigoPerfil, "COMISIONA", StringComparison.OrdinalIgnoreCase))
                {
                    capturadoPropio = f;
                    return Task.FromResult<IEnumerable<DetalleIncentivosInternacionalPorPlanInfo>>(new List<DetalleIncentivosInternacionalPorPlanInfo>
                    {
                        new()
                        {
                            IdVendedor = idGerente,
                            IdPlan = 10,
                            IdGrupoProducto = 1,
                            IdProducto = 2,
                            VentasMesActualCobradas = 1,
                            PuntosGanadosPlan = 5,
                            TotalPuntosDigitalizadosPlan = 2
                        }
                    });
                }

                if (f.IdsLugares is { Count: 1 } && f.IdsLugares[0] == idLugar && string.Equals(f.CodigoPerfil, "COMISIONA", StringComparison.OrdinalIgnoreCase))
                {
                    capturadoAgencia = f;
                    return Task.FromResult<IEnumerable<DetalleIncentivosInternacionalPorPlanInfo>>(new List<DetalleIncentivosInternacionalPorPlanInfo>
                    {
                        new()
                        {
                            IdVendedor = Guid.NewGuid(),
                            IdPlan = 10,
                            IdGrupoProducto = 1,
                            IdProducto = 2,
                            VentasMesActualCobradas = 2,
                            PuntosGanadosPlan = 8,
                            TotalPuntosDigitalizadosPlan = 4
                        },
                        new()
                        {
                            IdVendedor = Guid.NewGuid(),
                            IdPlan = 10,
                            IdGrupoProducto = 1,
                            IdProducto = 2,
                            VentasMesActualCobradas = 1,
                            PuntosGanadosPlan = 4,
                            TotalPuntosDigitalizadosPlan = 1
                        }
                    });
                }

                return Task.FromResult(Enumerable.Empty<DetalleIncentivosInternacionalPorPlanInfo>());
            });

        var resultado = (await _casoDeUso.EjecutarAsync(filtro)).ToList();

        Assert.NotNull(capturadoPropio);
        Assert.NotNull(capturadoAgencia);
        Assert.Single(capturadoPropio!.IdsVendedores!);
        Assert.Equal(idGerente, capturadoPropio.IdsVendedores![0]);
        Assert.Null(capturadoPropio.IdsGerentes);
        Assert.Single(capturadoAgencia!.IdsLugares!);
        Assert.Equal(idLugar, capturadoAgencia.IdsLugares![0]);

        Assert.Single(resultado);
        Assert.Equal(5, resultado[0].TotalPuntosGanados);
        Assert.Equal(3, resultado[0].NumeroVendedores);
        Assert.Single(resultado[0].DetallePorPlan);
        Assert.Single(resultado[0].DetallePorPlanVentasLugaresGerencia);
        Assert.Equal(3, resultado[0].DetallePorPlanVentasLugaresGerencia[0].VentasMesActualCobradas);
        Assert.Equal(12, resultado[0].DetallePorPlanVentasLugaresGerencia[0].PuntosGanadosPlan);

        _mockPorPlan.Verify(
            p => p.EjecutarAsync(It.IsAny<FiltroVentasResumen>(), It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }
}
