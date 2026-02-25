using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="ResolverFiltrosProductosDigitalizacionHelper"/>.
/// </summary>
public class ResolverFiltrosProductosDigitalizacionHelperPruebasUnitarias
{
    [Fact]
    public async Task ResolverIdsGrupoProductoAsync_ConValoresNull_DeberiaRetornarListaVacia()
    {
        var mockServicio = new Mock<IConversionCodigosAffinityServicio>();

        var resultado = await ResolverFiltrosProductosDigitalizacionHelper.ResolverIdsGrupoProductoAsync(
            null,
            mockServicio.Object,
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal(0, resultado.Count);
        mockServicio.Verify(
            s => s.ObtenerCodigoAffinityDesdeGuidAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ResolverIdsGrupoProductoAsync_ConValoresEnterosPositivos_DeberiaRetornarListaSinLlamarServicio()
    {
        var mockServicio = new Mock<IConversionCodigosAffinityServicio>();
        var valores = new object?[] { 10, 20 };

        var resultado = await ResolverFiltrosProductosDigitalizacionHelper.ResolverIdsGrupoProductoAsync(
            valores,
            mockServicio.Object,
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal(2, resultado.Count);
        Assert.Contains(10, resultado);
        Assert.Contains(20, resultado);
        mockServicio.Verify(
            s => s.ObtenerCodigoAffinityDesdeGuidAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ResolverIdsProductoAsync_ConValoresNull_DeberiaRetornarListaVacia()
    {
        var mockServicio = new Mock<IConversionCodigosAffinityServicio>();

        var resultado = await ResolverFiltrosProductosDigitalizacionHelper.ResolverIdsProductoAsync(
            null,
            mockServicio.Object,
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal(0, resultado.Count);
    }

    [Fact]
    public async Task ResolverIdsPlanAsync_ConValoresNull_DeberiaRetornarListaVacia()
    {
        var mockServicio = new Mock<IConversionCodigosAffinityServicio>();

        var resultado = await ResolverFiltrosProductosDigitalizacionHelper.ResolverIdsPlanAsync(
            null,
            mockServicio.Object,
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal(0, resultado.Count);
    }
}
