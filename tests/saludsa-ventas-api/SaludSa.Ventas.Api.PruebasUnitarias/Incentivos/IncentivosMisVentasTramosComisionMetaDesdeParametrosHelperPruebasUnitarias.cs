using SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Api.PruebasUnitarias.Incentivos;

public class IncentivosMisVentasTramosComisionMetaDesdeParametrosHelperPruebasUnitarias
{
    [Fact]
    public void MapearDesdeTramosPareados_GeneraEtiquetasYMontos()
    {
        var tramos = new List<IncentivoParametroMetaTramoPareadoDto>
        {
            new()
            {
                IndiceTramo = 1,
                CantidadPuntos = new ParametroIncentivoDto { Valor = "20", TipoParametro = "CANTIDAD" },
                ValorMonetario = new ParametroIncentivoDto { Valor = "40.00", TipoParametro = "VALOR_MONETARIO" }
            },
            new()
            {
                IndiceTramo = 0,
                CantidadPuntos = new ParametroIncentivoDto { Valor = "15", TipoParametro = "CANTIDAD" },
                ValorMonetario = new ParametroIncentivoDto { Valor = "30", TipoParametro = "VALOR_MONETARIO" }
            }
        };

        var card = IncentivosMisVentasTramosComisionMetaDesdeParametrosHelper.MapearDesdeTramosPareados(tramos);

        Assert.Equal(2, card.Count);
        Assert.Equal(0, card[0].Orden);
        Assert.Equal("Por cada 15 puntos", card[0].Etiqueta);
        Assert.Equal(30m, card[0].MontoUsd);
        Assert.Equal(1, card[1].Orden);
        Assert.Contains("20", card[1].Etiqueta, StringComparison.Ordinal);
        Assert.Equal(40m, card[1].MontoUsd);
    }

    [Fact]
    public void SeleccionarGrupoPorIdPerfil_PrefiereCoincidencia()
    {
        var idP = Guid.NewGuid();
        var grupos = new List<IncentivoParametrosMetaPorPerfilGrupoDto>
        {
            new() { IdPerfil = null, TramosMeta = new List<IncentivoParametroMetaTramoPareadoDto>() },
            new() { IdPerfil = idP, TramosMeta = new List<IncentivoParametroMetaTramoPareadoDto>() }
        };

        var g = IncentivosMisVentasTramosComisionMetaDesdeParametrosHelper.SeleccionarGrupoPorIdPerfil(grupos, idP);
        Assert.Same(grupos[1], g);
    }
}
