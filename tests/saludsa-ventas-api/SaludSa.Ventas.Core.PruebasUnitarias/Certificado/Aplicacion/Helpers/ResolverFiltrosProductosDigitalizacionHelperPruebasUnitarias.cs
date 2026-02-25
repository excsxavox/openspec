using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="ResolverFiltrosProductosDigitalizacionHelper"/>.
/// </summary>
public class ResolverFiltrosProductosDigitalizacionHelperPruebasUnitarias
{
    private readonly Mock<IConversionCodigosAffinityServicio> _mockServicio = new();
    private readonly CancellationToken _ct = default;

    #region ResolverIdsGrupoProductoAsync

    [Fact]
    public async Task ResolverIdsGrupoProductoAsync_ValoresNull_DeberiaRetornarListaVacia()
    {
        var resultado = await ResolverFiltrosProductosDigitalizacionHelper.ResolverIdsGrupoProductoAsync(
            null, _mockServicio.Object, _ct);

        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ResolverIdsGrupoProductoAsync_ValoresVacios_DeberiaRetornarListaVacia()
    {
        var resultado = await ResolverFiltrosProductosDigitalizacionHelper.ResolverIdsGrupoProductoAsync(
            Array.Empty<object?>(), _mockServicio.Object, _ct);

        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ResolverIdsGrupoProductoAsync_IntPositivo_DeberiaIncluirId()
    {
        var valores = new object[] { 10 };
        var resultado = await ResolverFiltrosProductosDigitalizacionHelper.ResolverIdsGrupoProductoAsync(
            valores, _mockServicio.Object, _ct);

        Assert.Single(resultado);
        Assert.Equal(10, resultado[0]);
    }

    [Fact]
    public async Task ResolverIdsGrupoProductoAsync_StringNumericoValido_DeberiaIncluirId()
    {
        var valores = new object[] { " 42 " };
        var resultado = await ResolverFiltrosProductosDigitalizacionHelper.ResolverIdsGrupoProductoAsync(
            valores, _mockServicio.Object, _ct);

        Assert.Single(resultado);
        Assert.Equal(42, resultado[0]);
    }

    [Fact]
    public async Task ResolverIdsGrupoProductoAsync_GuidConServicioQueRetornaCodigo_DeberiaIncluirId()
    {
        var guid = Guid.NewGuid();
        _mockServicio
            .Setup(s => s.ObtenerCodigoAffinityDesdeGuidAsync(guid, "GRUPOS_PRODUCTO", _ct))
            .ReturnsAsync("7");

        var valores = new object[] { guid };
        var resultado = await ResolverFiltrosProductosDigitalizacionHelper.ResolverIdsGrupoProductoAsync(
            valores, _mockServicio.Object, _ct);

        Assert.Single(resultado);
        Assert.Equal(7, resultado[0]);
    }

    [Fact]
    public async Task ResolverIdsGrupoProductoAsync_VariosValoresValidos_DeberiaRetornarSinDuplicados()
    {
        var guid = Guid.NewGuid();
        _mockServicio
            .Setup(s => s.ObtenerCodigoAffinityDesdeGuidAsync(guid, "GRUPOS_PRODUCTO", _ct))
            .ReturnsAsync("5");

        var valores = new object[] { 3, "3", 5, guid, null, "" };
        var resultado = await ResolverFiltrosProductosDigitalizacionHelper.ResolverIdsGrupoProductoAsync(
            valores, _mockServicio.Object, _ct);

        Assert.Equal(2, resultado.Count);
        Assert.Contains(3, resultado);
        Assert.Contains(5, resultado);
    }

    #endregion

    #region ResolverIdsProductoAsync

    [Fact]
    public async Task ResolverIdsProductoAsync_IntPositivo_DeberiaIncluirId()
    {
        var valores = new object[] { 20 };
        var resultado = await ResolverFiltrosProductosDigitalizacionHelper.ResolverIdsProductoAsync(
            valores, _mockServicio.Object, _ct);

        Assert.Single(resultado);
        Assert.Equal(20, resultado[0]);
    }

    [Fact]
    public async Task ResolverIdsProductoAsync_GuidConServicioQueRetornaCodigo_DeberiaIncluirId()
    {
        var guid = Guid.NewGuid();
        _mockServicio
            .Setup(s => s.ObtenerCodigoAffinityDesdeGuidAsync(guid, "PRODUCTOS", _ct))
            .ReturnsAsync("100");

        var valores = new object[] { guid };
        var resultado = await ResolverFiltrosProductosDigitalizacionHelper.ResolverIdsProductoAsync(
            valores, _mockServicio.Object, _ct);

        Assert.Single(resultado);
        Assert.Equal(100, resultado[0]);
    }

    #endregion

    #region ResolverIdsPlanAsync

    [Fact]
    public async Task ResolverIdsPlanAsync_IntPositivo_DeberiaIncluirId()
    {
        var valores = new object[] { 15 };
        var resultado = await ResolverFiltrosProductosDigitalizacionHelper.ResolverIdsPlanAsync(
            valores, _mockServicio.Object, _ct);

        Assert.Single(resultado);
        Assert.Equal(15, resultado[0]);
    }

    [Fact]
    public async Task ResolverIdsPlanAsync_GuidConServicioQueRetornaCodigo_DeberiaIncluirId()
    {
        var guid = Guid.NewGuid();
        _mockServicio
            .Setup(s => s.ObtenerCodigoAffinityDesdeGuidAsync(guid, "PLANES", _ct))
            .ReturnsAsync("8");

        var valores = new object[] { guid };
        var resultado = await ResolverFiltrosProductosDigitalizacionHelper.ResolverIdsPlanAsync(
            valores, _mockServicio.Object, _ct);

        Assert.Single(resultado);
        Assert.Equal(8, resultado[0]);
    }

    #endregion

    #region Valores ignorados (sin impacto en resultado)

    [Fact]
    public async Task ResolverIdsGrupoProductoAsync_IntCeroONegativo_NoDeberiaIncluir()
    {
        var valores = new object[] { 0, -1 };
        var resultado = await ResolverFiltrosProductosDigitalizacionHelper.ResolverIdsGrupoProductoAsync(
            valores, _mockServicio.Object, _ct);

        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ResolverIdsGrupoProductoAsync_GuidEmpty_NoDeberiaLlamarServicio()
    {
        var valores = new object[] { Guid.Empty };
        var resultado = await ResolverFiltrosProductosDigitalizacionHelper.ResolverIdsGrupoProductoAsync(
            valores, _mockServicio.Object, _ct);

        Assert.Empty(resultado);
        _mockServicio.Verify(
            s => s.ObtenerCodigoAffinityDesdeGuidAsync(It.IsAny<Guid>(), It.IsAny<string>(), _ct),
            Times.Never);
    }

    [Fact]
    public async Task ResolverIdsGrupoProductoAsync_GuidConServicioQueRetornaNull_NoDeberiaIncluir()
    {
        var guid = Guid.NewGuid();
        _mockServicio
            .Setup(s => s.ObtenerCodigoAffinityDesdeGuidAsync(guid, "GRUPOS_PRODUCTO", _ct))
            .ReturnsAsync<string?>(null);

        var valores = new object[] { guid };
        var resultado = await ResolverFiltrosProductosDigitalizacionHelper.ResolverIdsGrupoProductoAsync(
            valores, _mockServicio.Object, _ct);

        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ResolverIdsGrupoProductoAsync_GuidConServicioQueRetornaNoNumerico_NoDeberiaIncluir()
    {
        var guid = Guid.NewGuid();
        _mockServicio
            .Setup(s => s.ObtenerCodigoAffinityDesdeGuidAsync(guid, "GRUPOS_PRODUCTO", _ct))
            .ReturnsAsync("abc");

        var valores = new object[] { guid };
        var resultado = await ResolverFiltrosProductosDigitalizacionHelper.ResolverIdsGrupoProductoAsync(
            valores, _mockServicio.Object, _ct);

        Assert.Empty(resultado);
    }

    #endregion
}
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
