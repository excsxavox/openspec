using SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Api.PruebasUnitarias.Incentivos;

public class IncentivosMisVentasReferenciasPuntosPorProductoPruebasUnitarias
{
    [Fact]
    public void ConstruirLista_TipoContieneAgrupa_EmparejaPuntosPorRelacionId()
    {
        var idAgrupa = Guid.NewGuid();
        var parametros = new List<ParametroIncentivoDto>
        {
            new()
            {
                Id = idAgrupa,
                Tipo = "CATALOGO_AGRUPA_PRODUCTO",
                Parametro = "10",
                Valor = "Familia Protegida",
                TipoParametro = IncentivosPuntosParametrizacionConstantes.TipoParametroAgrupacionPorProducto,
                RelacionId = "501"
            },
            new()
            {
                Id = Guid.NewGuid(),
                Tipo = IncentivosPuntosParametrizacionConstantes.TipoParametroIncentivoPunto,
                Parametro = IncentivosPuntosParametrizacionConstantes.ParametroFilaTipoPuntoCantidad,
                TipoParametro = IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntos,
                RelacionId = "501",
                Valor = "1"
            }
        };

        var catalogo = IncentivosReferenciasCatalogoPuntosDesdeParametrosHelper.ConstruirLista(
            parametros,
            FiltroTipoFilaCatalogoAgrupacionPuntos.TipoContieneAgrupa);

        Assert.Single(catalogo);
        Assert.Equal("Familia Protegida", catalogo[0].Nombre);
        Assert.Equal(1m, catalogo[0].Multiplicador);

        var tarjeta = IncentivosMisVentasReferenciasPuntosPorProductoDesdeCatalogoHelper.MapearDesdeReferenciasCatalogo(catalogo);
        Assert.Single(tarjeta);
        Assert.Equal("Familia Protegida", tarjeta[0].NombreProducto);
        Assert.Equal(1m, tarjeta[0].Puntos);
        Assert.Equal("10", tarjeta[0].CodigoProducto);
        Assert.Equal(0, tarjeta[0].Orden);
    }

    [Fact]
    public void ResolverMultiplicador_RecorreRelacionIdEnOrden_PrimerTokenConPuntoGana()
    {
        var parametros = new List<ParametroIncentivoDto>
        {
            new()
            {
                Id = Guid.NewGuid(),
                Tipo = "AGRUPA_X",
                Parametro = "1",
                Valor = "Producto",
                RelacionId = "999, 502 , 501"
            },
            new()
            {
                Id = Guid.NewGuid(),
                Tipo = IncentivosPuntosParametrizacionConstantes.TipoParametroIncentivoPunto,
                Parametro = IncentivosPuntosParametrizacionConstantes.ParametroFilaTipoPuntoCantidad,
                TipoParametro = IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntos,
                RelacionId = "501",
                Valor = "4"
            }
        };

        var m = IncentivosPuntosReferenciasCatalogoMultiplicadorHelper.ResolverMultiplicadorDesdeRelacionIdsPuntos(
            "999, 502 , 501",
            parametros);
        Assert.Equal(4m, m);
    }

    [Fact]
    public void ResolverMultiplicador_SinNumeroPuntos_UsaNumeroPuntosUpgrade()
    {
        var parametros = new List<ParametroIncentivoDto>
        {
            new()
            {
                Id = Guid.NewGuid(),
                Tipo = IncentivosPuntosParametrizacionConstantes.TipoParametroIncentivoAgrupacion,
                Parametro = "1",
                Valor = "Solo upgrade",
                RelacionId = "88"
            },
            new()
            {
                Id = Guid.NewGuid(),
                Tipo = IncentivosPuntosParametrizacionConstantes.TipoParametroIncentivoPunto,
                Parametro = IncentivosPuntosParametrizacionConstantes.ParametroFilaTipoPuntoCantidad,
                TipoParametro = IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntosUpgrade,
                RelacionId = "88",
                Valor = "2"
            }
        };

        var m = IncentivosPuntosReferenciasCatalogoMultiplicadorHelper.ResolverMultiplicadorDesdeRelacionIdsPuntos("88", parametros);
        Assert.Equal(2m, m);
    }

    [Fact]
    public void ResolverMultiplicador_PrefiereNumeroPuntosAntesQueUpgradeMismoRelacionId()
    {
        var parametros = new List<ParametroIncentivoDto>
        {
            new()
            {
                Id = Guid.NewGuid(),
                Tipo = IncentivosPuntosParametrizacionConstantes.TipoParametroIncentivoPunto,
                Parametro = IncentivosPuntosParametrizacionConstantes.ParametroFilaTipoPuntoCantidad,
                TipoParametro = IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntosUpgrade,
                RelacionId = "1",
                Valor = "9"
            },
            new()
            {
                Id = Guid.NewGuid(),
                Tipo = IncentivosPuntosParametrizacionConstantes.TipoParametroIncentivoPunto,
                Parametro = IncentivosPuntosParametrizacionConstantes.ParametroFilaTipoPuntoCantidad,
                TipoParametro = IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntos,
                RelacionId = "1",
                Valor = "3"
            }
        };

        var m = IncentivosPuntosReferenciasCatalogoMultiplicadorHelper.ResolverMultiplicadorDesdeRelacionIdsPuntos("1", parametros);
        Assert.Equal(3m, m);
    }

    [Fact]
    public void ConstruirLista_TipoContieneAgrupa_IncluyeAgrupacionEstandar_IgnoraOtrosTipos()
    {
        var parametros = new List<ParametroIncentivoDto>
        {
            new()
            {
                Id = Guid.NewGuid(),
                Tipo = IncentivosPuntosParametrizacionConstantes.TipoParametroIncentivoAgrupacion,
                Parametro = "1",
                Valor = "Producto estándar",
                RelacionId = null
            },
            new()
            {
                Id = Guid.NewGuid(),
                Tipo = "META",
                Parametro = "x",
                Valor = "No catálogo",
                RelacionId = null
            }
        };

        var conAgrupa = IncentivosReferenciasCatalogoPuntosDesdeParametrosHelper.ConstruirLista(
            parametros,
            FiltroTipoFilaCatalogoAgrupacionPuntos.TipoContieneAgrupa);
        Assert.Single(conAgrupa);
        Assert.Equal("Producto estándar", conAgrupa[0].Nombre);

        var estricto = IncentivosReferenciasCatalogoPuntosDesdeParametrosHelper.ConstruirLista(
            parametros,
            FiltroTipoFilaCatalogoAgrupacionPuntos.TipoCoincideAgrupacion);
        Assert.Single(estricto);
        Assert.Equal("Producto estándar", estricto[0].Nombre);
    }

    [Fact]
    public void ResolverMultiplicador_IgnoraPuntoSiParametroNoEsCantidad()
    {
        var parametros = new List<ParametroIncentivoDto>
        {
            new()
            {
                Id = Guid.NewGuid(),
                Tipo = IncentivosPuntosParametrizacionConstantes.TipoParametroIncentivoPunto,
                Parametro = "OTRO",
                TipoParametro = IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntos,
                RelacionId = "7",
                Valor = "99"
            },
            new()
            {
                Id = Guid.NewGuid(),
                Tipo = IncentivosPuntosParametrizacionConstantes.TipoParametroIncentivoPunto,
                Parametro = IncentivosPuntosParametrizacionConstantes.ParametroFilaTipoPuntoCantidad,
                TipoParametro = IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntos,
                RelacionId = "7",
                Valor = "5"
            }
        };

        var m = IncentivosPuntosReferenciasCatalogoMultiplicadorHelper.ResolverMultiplicadorDesdeRelacionIdsPuntos("7", parametros);
        Assert.Equal(5m, m);
    }
}
