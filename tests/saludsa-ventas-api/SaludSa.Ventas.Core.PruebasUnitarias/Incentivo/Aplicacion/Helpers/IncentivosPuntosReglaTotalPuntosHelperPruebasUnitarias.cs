using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.Helpers;

public sealed class IncentivosPuntosReglaTotalPuntosHelperPruebasUnitarias
{
    private static readonly Guid IdCompania = Guid.Parse("9D301D44-352B-4A4A-827A-CFC8E02DDFFC");

    [Fact]
    public void SumarPorVentas_TresProductoXyDosZ_UsaValorPuntoPorVenta()
    {
        var parametros = new List<ParametroIncentivoDto>
        {
            FilaPunto("10", "2.00", IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntos),
            FilaPunto("20", "4.00", IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntos)
        };

        var (mapN, mapU) = IncentivosPuntosReglaTotalPuntosHelper.ConstruirMapasPuntosPorProducto(
            parametros,
            IdCompania,
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 31));

        decimal total = 0;
        total += IncentivosPuntosReglaTotalPuntosHelper.ObtenerPuntosVentaParaReglaMotor(
            VentaBase(10, upgrade: false), mapN, mapU);
        total += IncentivosPuntosReglaTotalPuntosHelper.ObtenerPuntosVentaParaReglaMotor(
            VentaBase(10, upgrade: false), mapN, mapU);
        total += IncentivosPuntosReglaTotalPuntosHelper.ObtenerPuntosVentaParaReglaMotor(
            VentaBase(10, upgrade: false), mapN, mapU);
        total += IncentivosPuntosReglaTotalPuntosHelper.ObtenerPuntosVentaParaReglaMotor(
            VentaBase(20, upgrade: false), mapN, mapU);
        total += IncentivosPuntosReglaTotalPuntosHelper.ObtenerPuntosVentaParaReglaMotor(
            VentaBase(20, upgrade: false), mapN, mapU);

        Assert.Equal(14m, total);
    }

    [Fact]
    public void VentaUpgrade_UsaMapaUpgradeNoElNormal()
    {
        var parametros = new List<ParametroIncentivoDto>
        {
            FilaPunto("5", "3.00", IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntos),
            FilaPunto("5", "9.00", IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntosUpgrade)
        };

        var (mapN, mapU) = IncentivosPuntosReglaTotalPuntosHelper.ConstruirMapasPuntosPorProducto(
            parametros,
            IdCompania,
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 31));

        var normal = IncentivosPuntosReglaTotalPuntosHelper.ObtenerPuntosVentaParaReglaMotor(
            VentaBase(5, upgrade: false), mapN, mapU);
        var upg = IncentivosPuntosReglaTotalPuntosHelper.ObtenerPuntosVentaParaReglaMotor(
            VentaBase(5, upgrade: true), mapN, mapU);

        Assert.Equal(3m, normal);
        Assert.Equal(9m, upg);
    }

    [Fact]
    public void DuplicadoMismoProducto_PrevaleceVigenciaDesdeMasReciente()
    {
        var parametros = new List<ParametroIncentivoDto>
        {
            FilaPunto("1", "1.00", IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntos, new DateOnly(2020, 1, 1)),
            FilaPunto("1", "5.00", IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntos, new DateOnly(2024, 4, 1))
        };

        var (mapN, _) = IncentivosPuntosReglaTotalPuntosHelper.ConstruirMapasPuntosPorProducto(
            parametros,
            IdCompania,
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 31));

        var p = IncentivosPuntosReglaTotalPuntosHelper.ObtenerPuntosVentaParaReglaMotor(
            VentaBase(1, upgrade: false), mapN, new Dictionary<int, decimal>());

        Assert.Equal(5m, p);
    }

    private static ParametroIncentivoDto FilaPunto(
        string relacionId,
        string valor,
        string tipoParametroFila,
        DateOnly? vigenciaDesde = null)
    {
        var desde = vigenciaDesde ?? new DateOnly(2018, 1, 1);
        return new ParametroIncentivoDto
        {
            Id = Guid.NewGuid(),
            Tipo = IncentivosPuntosParametrizacionConstantes.TipoParametroIncentivoPunto,
            TipoParametro = tipoParametroFila,
            Valor = valor,
            RelacionId = relacionId,
            IdCompania = IdCompania,
            VigenciaDesde = desde,
            VigenciaHasta = null
        };
    }

    private static Venta VentaBase(int idProducto, bool upgrade)
    {
        return new Venta
        {
            IdVentas = Guid.NewGuid(),
            IdProducto = idProducto,
            IdVentasPadre = upgrade ? Guid.NewGuid() : null,
            IdCompania = IdCompania
        };
    }
}
