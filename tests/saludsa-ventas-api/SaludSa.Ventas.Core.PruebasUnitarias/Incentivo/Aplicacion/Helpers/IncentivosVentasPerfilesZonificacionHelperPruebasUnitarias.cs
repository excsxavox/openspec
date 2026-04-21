using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Pruebas de partición de <c>perfiles</c> y resolución de ids para filtro de <c>ZonificacionVenta</c>.
/// </summary>
public sealed class IncentivosVentasPerfilesZonificacionHelperPruebasUnitarias
{
    private static readonly Guid IdV = Guid.Parse("10000000-0000-0000-0000-000000000001");
    private static readonly Guid IdG = Guid.Parse("20000000-0000-0000-0000-000000000002");
    private static readonly Guid IdGc = Guid.Parse("30000000-0000-0000-0000-000000000003");

    private static PerfilIncentivoExportacionEntrada P(Guid id, string codigo) => new() { IdPerfil = id, CodigoPerfil = codigo };

    private static List<PerfilIncentivoExportacionEntrada> ListaMixta() =>
        new()
        {
            P(IdV, "VENDEDOR"),
            P(IdG, "GERENTE"),
            P(IdGc, "GERENTE,COMISIONA")
        };

    [Fact]
    public void RaizIncluyeFlujoGerente_ConSeparadoresComaYPuntoYComa_DeberiaSerVerdadero()
    {
        Assert.True(IncentivosVentasPerfilesZonificacionHelper.RaizIncluyeFlujoGerente("VENDEDOR,GERENTE"));
        Assert.True(IncentivosVentasPerfilesZonificacionHelper.RaizIncluyeFlujoGerente("GERENTE;COMISIONA"));
        Assert.True(IncentivosVentasPerfilesZonificacionHelper.RaizIncluyeFlujoGerente("OTRO|GERENTE"));
    }

    [Fact]
    public void RaizIncluyeFlujoVendedor_ConSeparadorBarra_DeberiaSerVerdadero()
    {
        Assert.True(IncentivosVentasPerfilesZonificacionHelper.RaizIncluyeFlujoVendedor("GERENTE|VENDEDOR"));
    }

    [Fact]
    public void FiltrarPerfilesPorTokenRol_Gerente_DeberiaIncluirGerenteComisionaYExcluirVendedor()
    {
        var lista = ListaMixta();
        var filtrados = IncentivosVentasPerfilesZonificacionHelper.FiltrarPerfilesPorTokenRol(
            lista,
            IncentivosVentasZonificacionHelper.CodigoPerfilGerente);

        Assert.Equal(2, filtrados.Count);
        Assert.Contains(filtrados, p => p.IdPerfil == IdG);
        Assert.Contains(filtrados, p => p.IdPerfil == IdGc);
        Assert.DoesNotContain(filtrados, p => p.IdPerfil == IdV);
    }

    [Fact]
    public void FiltrarPerfilesPorTokenRol_Vendedor_DeberiaExcluirGerentePuro()
    {
        var lista = ListaMixta();
        var filtrados = IncentivosVentasPerfilesZonificacionHelper.FiltrarPerfilesPorTokenRol(
            lista,
            IncentivosVentasZonificacionHelper.CodigoPerfilVendedor);

        Assert.Single(filtrados);
        Assert.Equal(IdV, filtrados[0].IdPerfil);
    }

    [Fact]
    public void ObtenerIdsPerfilZonificacionDesdePerfilesYPorRaiz_RaizSoloGerente_DeberiaDevolverSoloIdsGerente()
    {
        var ids = IncentivosVentasPerfilesZonificacionHelper.ObtenerIdsPerfilZonificacionDesdePerfilesYPorRaiz(
            ListaMixta(),
            "GERENTE");

        Assert.NotNull(ids);
        Assert.Equal(2, ids!.Count);
        Assert.Contains(IdG, ids);
        Assert.Contains(IdGc, ids);
        Assert.DoesNotContain(IdV, ids);
    }

    [Fact]
    public void ObtenerIdsPerfilZonificacionDesdePerfilesYPorRaiz_RaizGerenteYVendedor_DeberiaUnirSublistas()
    {
        var ids = IncentivosVentasPerfilesZonificacionHelper.ObtenerIdsPerfilZonificacionDesdePerfilesYPorRaiz(
            ListaMixta(),
            "GERENTE,VENDEDOR");

        Assert.NotNull(ids);
        Assert.Equal(3, ids!.Count);
        Assert.Contains(IdV, ids);
        Assert.Contains(IdG, ids);
        Assert.Contains(IdGc, ids);
    }

    [Fact]
    public void ObtenerIdsPerfilZonificacionDesdePerfilesYPorRaiz_RaizSinTokenGerenteNiVendedor_DeberiaUsarTodosLosIds()
    {
        var ids = IncentivosVentasPerfilesZonificacionHelper.ObtenerIdsPerfilZonificacionDesdePerfilesYPorRaiz(
            ListaMixta(),
            "PERFIL_OTRO");

        Assert.NotNull(ids);
        Assert.Equal(3, ids!.Count);
    }

    [Fact]
    public void ObtenerMensajeErrorSiNingunPerfilParaFlujosActivos_RaizGerenteSinItemGerente_DeberiaRetornarMensaje()
    {
        var soloVendedor = new List<PerfilIncentivoExportacionEntrada> { P(IdV, "VENDEDOR") };
        var msg = IncentivosVentasPerfilesZonificacionHelper.ObtenerMensajeErrorSiNingunPerfilParaFlujosActivos(
            soloVendedor,
            "GERENTE");

        Assert.NotNull(msg);
        Assert.Contains("GERENTE", msg, StringComparison.Ordinal);
        Assert.Contains("perfiles", msg, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ObtenerMensajeErrorSiNingunPerfilParaFlujosActivos_RaizVendedorSinItemVendedor_DeberiaRetornarMensaje()
    {
        var soloGerente = new List<PerfilIncentivoExportacionEntrada> { P(IdG, "GERENTE") };
        var msg = IncentivosVentasPerfilesZonificacionHelper.ObtenerMensajeErrorSiNingunPerfilParaFlujosActivos(
            soloGerente,
            "VENDEDOR");

        Assert.NotNull(msg);
        Assert.Contains("VENDEDOR", msg, StringComparison.Ordinal);
    }

    [Fact]
    public void ObtenerMensajeErrorSiNingunPerfilParaFlujosActivos_RaizGerenteYVendedorConListaMixta_DeberiaSerNull()
    {
        Assert.Null(
            IncentivosVentasPerfilesZonificacionHelper.ObtenerMensajeErrorSiNingunPerfilParaFlujosActivos(
                ListaMixta(),
                "GERENTE,VENDEDOR"));
    }

    [Fact]
    public void FiltrarPerfilesPorTokenRol_TokenVacio_DeberiaLanzarArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            IncentivosVentasPerfilesZonificacionHelper.FiltrarPerfilesPorTokenRol(ListaMixta(), "   "));
    }
}
