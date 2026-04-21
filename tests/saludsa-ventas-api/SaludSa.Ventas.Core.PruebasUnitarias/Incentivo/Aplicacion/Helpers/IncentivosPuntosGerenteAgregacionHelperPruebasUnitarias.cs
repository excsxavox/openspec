using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using ZonificacionVentaEntidad = SaludSa.Ventas.Core.ZonificacionVenta.Entidades.ZonificacionVenta;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.Helpers;

public sealed class IncentivosPuntosGerenteAgregacionHelperPruebasUnitarias
{
    private static readonly Guid IdCompania = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid IdGerente = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid IdVendedor = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid IdLugar = Guid.Parse("44444444-4444-4444-4444-444444444444");

    [Fact]
    public void DebeAgregarVentasEquipoBajoAgregadoGerente_SinPerfiles_SoloCodigoGerente_True()
    {
        Assert.True(IncentivosPuntosGerenteAgregacionHelper.DebeAgregarVentasEquipoBajoAgregadoGerente(null, "GERENTE"));
    }

    [Fact]
    public void EsInformeGerenteIncentivosPuntosSinFlujoVendedor_GerenteComisiona_True()
    {
        Assert.True(IncentivosPuntosGerenteAgregacionHelper.EsInformeGerenteIncentivosPuntosSinFlujoVendedor("GERENTE, COMISIONA"));
    }

    [Fact]
    public void DebeAgregarVentasEquipoBajoAgregadoGerente_RaizIncluyeVendedor_False()
    {
        var perfiles = new List<PerfilIncentivoExportacionEntrada>
        {
            new() { IdPerfil = Guid.NewGuid(), CodigoPerfil = "GERENTE" }
        };

        Assert.False(IncentivosPuntosGerenteAgregacionHelper.DebeAgregarVentasEquipoBajoAgregadoGerente(perfiles, "GERENTE,VENDEDOR"));
    }

    [Fact]
    public void ResolverIdVendedorAgregadoGerenteIncentivosPuntos_VentaDeVendedorMismoLugar_DevuelveGerente()
    {
        var inicio = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var zonas = new List<ZonificacionVentaEntidad>
        {
            new()
            {
                IdCompania = IdCompania,
                IdUsuario = IdGerente,
                IdLugar = IdLugar,
                CodigoPerfil = IncentivosVentasZonificacionHelper.CodigoPerfilGerente,
                FechaInicioCambio = inicio,
                FechaFinCambio = null
            },
            new()
            {
                IdCompania = IdCompania,
                IdUsuario = IdVendedor,
                IdLugar = IdLugar,
                CodigoPerfil = IncentivosVentasZonificacionHelper.CodigoPerfilVendedor,
                FechaInicioCambio = inicio,
                FechaFinCambio = null
            }
        };

        var fechaVenta = new DateTime(2025, 1, 15, 12, 0, 0, DateTimeKind.Unspecified);
        var idsGerentes = new List<Guid> { IdGerente };

        var agregado = IncentivosPuntosGerenteAgregacionHelper.ResolverIdVendedorAgregadoGerenteIncentivosPuntos(
            zonas,
            IdCompania,
            IdVendedor,
            IdLugar,
            fechaVenta,
            idsGerentes);

        Assert.Equal(IdGerente, agregado);
    }

    [Fact]
    public void ResolverIdVendedorAgregadoGerenteIncentivosPuntos_VentaPropiaGerente_DevuelveGerente()
    {
        var inicio = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var zonas = new List<ZonificacionVentaEntidad>
        {
            new()
            {
                IdCompania = IdCompania,
                IdUsuario = IdGerente,
                IdLugar = IdLugar,
                CodigoPerfil = IncentivosVentasZonificacionHelper.CodigoPerfilGerente,
                FechaInicioCambio = inicio,
                FechaFinCambio = null
            }
        };

        var fechaVenta = new DateTime(2025, 1, 10, 0, 0, 0, DateTimeKind.Unspecified);
        var idsGerentes = new List<Guid> { IdGerente };

        var agregado = IncentivosPuntosGerenteAgregacionHelper.ResolverIdVendedorAgregadoGerenteIncentivosPuntos(
            zonas,
            IdCompania,
            IdGerente,
            IdLugar,
            fechaVenta,
            idsGerentes);

        Assert.Equal(IdGerente, agregado);
    }
}
