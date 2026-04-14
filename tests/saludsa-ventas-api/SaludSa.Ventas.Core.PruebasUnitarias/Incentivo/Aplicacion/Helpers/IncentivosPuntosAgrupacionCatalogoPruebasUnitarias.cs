using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.Helpers;

public sealed class IncentivosPuntosAgrupacionCatalogoPruebasUnitarias
{
    private static readonly Guid IdCompania = Guid.Parse("9D301D44-352B-4A4A-827A-CFC8E02DDFFC");

    [Fact]
    public void PermiteVenta_ProductoEnCatalogo_True()
    {
        var parametros = new List<ParametroIncentivoDto>
        {
            FilaAgrupacion("28", IncentivosPuntosParametrizacionConstantes.TipoParametroAgrupacionPorProducto)
        };
        var cat = IncentivosPuntosAgrupacionCatalogo.Crear(
            parametros,
            IdCompania,
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 31));
        var v = new Venta { IdProducto = 28, IdGrupoProducto = 999 };

        Assert.True(cat.PermiteVenta(v));
    }

    [Fact]
    public void PermiteVenta_GrupoEnCatalogo_True()
    {
        var parametros = new List<ParametroIncentivoDto>
        {
            FilaAgrupacion("46", IncentivosPuntosParametrizacionConstantes.TipoParametroAgrupacionPorGrupoProducto)
        };
        var cat = IncentivosPuntosAgrupacionCatalogo.Crear(
            parametros,
            IdCompania,
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 31));
        var v = new Venta { IdProducto = 1, IdGrupoProducto = 46 };

        Assert.True(cat.PermiteVenta(v));
    }

    [Fact]
    public void PermiteVenta_GrupoRelacionIdContieneIdGrupoProducto_True()
    {
        var parametros = new List<ParametroIncentivoDto>
        {
            new()
            {
                Id = Guid.NewGuid(),
                Tipo = IncentivosPuntosParametrizacionConstantes.TipoParametroIncentivoAgrupacion,
                TipoParametro = IncentivosPuntosParametrizacionConstantes.TipoParametroAgrupacionPorGrupoProducto,
                Parametro = "46",
                RelacionId = "99,100",
                Valor = "HOGAR",
                Descripcion = "Desc",
                IdCompania = IdCompania,
                VigenciaDesde = new DateOnly(2025, 1, 1),
                VigenciaHasta = null
            }
        };
        var cat = IncentivosPuntosAgrupacionCatalogo.Crear(
            parametros,
            IdCompania,
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 31));
        var v = new Venta { IdProducto = 1, IdPlan = 1, IdGrupoProducto = 99 };

        Assert.True(cat.PermiteVenta(v));
    }

    [Fact]
    public void PermiteVenta_FueraDeCatalogo_False()
    {
        var parametros = new List<ParametroIncentivoDto>
        {
            FilaAgrupacion("28", IncentivosPuntosParametrizacionConstantes.TipoParametroAgrupacionPorProducto)
        };
        var cat = IncentivosPuntosAgrupacionCatalogo.Crear(
            parametros,
            IdCompania,
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 31));
        var v = new Venta { IdProducto = 99, IdGrupoProducto = 99 };

        Assert.False(cat.PermiteVenta(v));
    }

    [Fact]
    public void ResolverAgrupacion_PriorizaProductoSobreGrupo()
    {
        var parametros = new List<ParametroIncentivoDto>
        {
            FilaAgrupacion("10", IncentivosPuntosParametrizacionConstantes.TipoParametroAgrupacionPorGrupoProducto, Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")),
            FilaAgrupacion("10", IncentivosPuntosParametrizacionConstantes.TipoParametroAgrupacionPorProducto, Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"))
        };
        var cat = IncentivosPuntosAgrupacionCatalogo.Crear(
            parametros,
            IdCompania,
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 31));
        var v = new Venta { IdProducto = 10, IdGrupoProducto = 10 };

        var fila = cat.ResolverAgrupacionParaVenta(v);

        Assert.NotNull(fila);
        Assert.Equal(Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"), fila!.Id);
    }

    private static ParametroIncentivoDto FilaAgrupacion(string parametro, string tipoParametro, Guid? id = null)
    {
        return new ParametroIncentivoDto
        {
            Id = id ?? Guid.NewGuid(),
            Tipo = IncentivosPuntosParametrizacionConstantes.TipoParametroIncentivoAgrupacion,
            TipoParametro = tipoParametro,
            Parametro = parametro,
            Valor = "Nombre",
            Descripcion = "Desc",
            IdCompania = IdCompania,
            VigenciaDesde = new DateOnly(2024, 1, 1),
            VigenciaHasta = null
        };
    }
}
