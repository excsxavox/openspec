using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Constantes;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas;

/// <summary>
/// Pruebas del resolvedor de perfil para métricas de ventas.
/// </summary>
public class ResolvedorPerfilMetricasVentasPruebasUnitarias
{
    private readonly ResolvedorPerfilMetricasVentas _sut = new();

    [Fact]
    public void Resolver_ListaVacia_DeberiaRetornarDesconocido()
    {
        var r = _sut.Resolver(Array.Empty<string>());
        Assert.Equal(MetricasVentasPerfilResuelto.Desconocido, r);
    }

    [Fact]
    public void Resolver_ConVendedor_DeberiaRetornarVendedor()
    {
        var r = _sut.Resolver(new[] { CodigosComponenteVentasMetricasConstantes.Vendedor });
        Assert.Equal(MetricasVentasPerfilResuelto.Vendedor, r);
    }

    [Fact]
    public void Resolver_ConGerente_DeberiaRetornarGerente()
    {
        var r = _sut.Resolver(new[] { CodigosComponenteVentasMetricasConstantes.Gerente });
        Assert.Equal(MetricasVentasPerfilResuelto.Gerente, r);
    }

    [Fact]
    public void Resolver_ConGerenteYVendedor_DeberiaPriorizarGerente()
    {
        var r = _sut.Resolver(new[]
        {
            CodigosComponenteVentasMetricasConstantes.Vendedor,
            CodigosComponenteVentasMetricasConstantes.Gerente
        });
        Assert.Equal(MetricasVentasPerfilResuelto.Gerente, r);
    }

    [Fact]
    public void Resolver_ConCadenaSeparadaPorComas_DeberiaReconocerAmbos()
    {
        var r = _sut.Resolver(new[] { "COMISIONA, gerente , otro" });
        Assert.Equal(MetricasVentasPerfilResuelto.Gerente, r);
    }

    [Fact]
    public void Resolver_ConComisiona_DeberiaRetornarComisiona()
    {
        var r = _sut.Resolver(new[] { CodigosComponenteVentasMetricasConstantes.Comisiona });
        Assert.Equal(MetricasVentasPerfilResuelto.Comisiona, r);
    }

    [Fact]
    public void Resolver_ConComisionaYVendedor_DeberiaPriorizarVendedor()
    {
        var r = _sut.Resolver(new[]
        {
            CodigosComponenteVentasMetricasConstantes.Comisiona,
            CodigosComponenteVentasMetricasConstantes.Vendedor,
        });
        Assert.Equal(MetricasVentasPerfilResuelto.Vendedor, r);
    }
}
