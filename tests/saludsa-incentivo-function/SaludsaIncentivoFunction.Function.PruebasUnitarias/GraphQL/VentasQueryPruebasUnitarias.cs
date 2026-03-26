using Moq;
using SaludSa.IncentivoFunction.Application.Puertos;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Function.GraphQL;

namespace SaludSa.IncentivoFunction.Function.PruebasUnitarias.GraphQL;

/// <summary>
/// Pruebas unitarias para <see cref="VentasQuery"/>, en particular GetVentasResumenHunter.
/// </summary>
public class VentasQueryPruebasUnitarias
{
    [Fact]
    public async Task GetVentasResumenHunter_ConUseCaseQueRetornaDatos_DeberiaRetornarListaHunter()
    {
        var mockUseCase = new Mock<IConsultarVentasResumenHunterUseCase>();
        var query = new VentasQuery();
        var idCompania = Guid.NewGuid();
        var idVendedor = Guid.NewGuid();
        var fechaInicio = new DateTime(2025, 1, 1);
        var fechaFin = new DateTime(2025, 12, 31);

        var esperado = new List<VentaResumenHunterInfo>
        {
            new()
            {
                IdVendedor = idVendedor,
                VentasTitularSolo = 4,
                VentasTitularFamilia = 6,
                TotalVentas = 10
            }
        };

        mockUseCase
            .Setup(u => u.EjecutarAsync(It.IsAny<FiltroVentasResumen>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(esperado);

        var resultado = await query.GetVentasResumenHunter(
            mockUseCase.Object,
            idCompania,
            fechaInicio,
            fechaFin,
            null,
            null,
            null,
            null,
            null,
            null,
            CancellationToken.None);

        Assert.NotNull(resultado);
        var lista = resultado.ToList();
        Assert.Single(lista);
        Assert.Equal(idVendedor, lista[0].IdVendedor);
        Assert.Equal(4, lista[0].VentasTitularSolo);
        Assert.Equal(6, lista[0].VentasTitularFamilia);
        Assert.Equal(10, lista[0].TotalVentas);

        mockUseCase.Verify(
            u => u.EjecutarAsync(
                It.Is<FiltroVentasResumen>(f =>
                    f.IdCompania == idCompania &&
                    f.FechaInicio == fechaInicio &&
                    f.FechaFin == fechaFin &&
                    f.IdsVendedores == null &&
                    f.IdsLugares == null),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetVentasResumenHunter_ConParametrosIdPlan_DeberiaArmarFiltroConParametros()
    {
        var mockUseCase = new Mock<IConsultarVentasResumenHunterUseCase>();
        var query = new VentasQuery();
        var idCompania = Guid.NewGuid();
        var parametros = new List<ParametroIncentivoInput>
        {
            new() { Parametro = "IdPlanTitularSolo", Valor = "100" },
            new() { Parametro = "IdPlanTitularFamilia", Valor = "200" }
        };

        mockUseCase
            .Setup(u => u.EjecutarAsync(It.IsAny<FiltroVentasResumen>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<VentaResumenHunterInfo>());

        await query.GetVentasResumenHunter(
            mockUseCase.Object,
            idCompania,
            new DateTime(2025, 1, 1),
            new DateTime(2025, 12, 31),
            null,
            null,
            parametros,
            null,
            null,
            null,
            CancellationToken.None);

        mockUseCase.Verify(
            u => u.EjecutarAsync(
                It.Is<FiltroVentasResumen>(f =>
                    f.IdCompania == idCompania &&
                    f.Parametros != null &&
                    f.Parametros.Count == 2 &&
                    f.Parametros.Any(p => p.Parametro == "IdPlanTitularSolo" && p.Valor == "100") &&
                    f.Parametros.Any(p => p.Parametro == "IdPlanTitularFamilia" && p.Valor == "200")),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetVentasResumenHunter_ConIdVendedoresYIdLugares_DeberiaPasarFiltrosAlUseCase()
    {
        var mockUseCase = new Mock<IConsultarVentasResumenHunterUseCase>();
        var query = new VentasQuery();
        var idCompania = Guid.NewGuid();
        var idVendedor1 = Guid.NewGuid();
        var idLugar1 = Guid.NewGuid();
        var idVendedores = new List<Guid> { idVendedor1 };
        var idLugares = new List<Guid> { idLugar1 };

        mockUseCase
            .Setup(u => u.EjecutarAsync(It.IsAny<FiltroVentasResumen>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<VentaResumenHunterInfo>());

        await query.GetVentasResumenHunter(
            mockUseCase.Object,
            idCompania,
            new DateTime(2025, 1, 1),
            new DateTime(2025, 12, 31),
            idVendedores,
            idLugares,
            null,
            null,
            null,
            null,
            CancellationToken.None);

        mockUseCase.Verify(
            u => u.EjecutarAsync(
                It.Is<FiltroVentasResumen>(f =>
                    f.IdsVendedores != null &&
                    f.IdsVendedores.Count == 1 &&
                    f.IdsVendedores[0] == idVendedor1 &&
                    f.IdsLugares != null &&
                    f.IdsLugares.Count == 1 &&
                    f.IdsLugares[0] == idLugar1),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetVentasResumenHunter_ConUseCaseVacio_DeberiaRetornarColeccionVacia()
    {
        var mockUseCase = new Mock<IConsultarVentasResumenHunterUseCase>();
        var query = new VentasQuery();

        mockUseCase
            .Setup(u => u.EjecutarAsync(It.IsAny<FiltroVentasResumen>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<VentaResumenHunterInfo>());

        var resultado = await query.GetVentasResumenHunter(
            mockUseCase.Object,
            Guid.NewGuid(),
            new DateTime(2025, 1, 1),
            new DateTime(2025, 12, 31),
            null,
            null,
            null,
            null,
            null,
            null,
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task GetVentasResumenHunter_ConCancellationToken_DeberiaPasarTokenAlUseCase()
    {
        var mockUseCase = new Mock<IConsultarVentasResumenHunterUseCase>();
        var query = new VentasQuery();
        var cts = new CancellationTokenSource();

        mockUseCase
            .Setup(u => u.EjecutarAsync(It.IsAny<FiltroVentasResumen>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<VentaResumenHunterInfo>());

        await query.GetVentasResumenHunter(
            mockUseCase.Object,
            Guid.NewGuid(),
            new DateTime(2025, 1, 1),
            new DateTime(2025, 12, 31),
            null,
            null,
            null,
            null,
            null,
            null,
            cts.Token);

        mockUseCase.Verify(
            u => u.EjecutarAsync(It.IsAny<FiltroVentasResumen>(), cts.Token),
            Times.Once);
    }
}
