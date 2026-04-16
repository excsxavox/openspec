using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo;

public class IncentivoParametrosMetaPorPerfilAgrupacionHelperPruebasUnitarias
{
    [Fact]
    public void AgruparPorIdPerfil_DosPerfilesUneTramosCorrectamente()
    {
        var idA = Guid.NewGuid();
        var idB = Guid.NewGuid();
        var monetarios = new List<ParametroIncentivoDto>
        {
            new() { Id = Guid.NewGuid(), IdPerfil = idA, Parametro = "CMP_VALOR_METAS", TipoParametro = "VALOR_MONETARIO" },
            new() { Id = Guid.NewGuid(), IdPerfil = idB, Parametro = "CMP_VALOR_METAS", TipoParametro = "VALOR_MONETARIO" }
        };
        var cantidades = new List<ParametroIncentivoDto>
        {
            new() { Id = Guid.NewGuid(), IdPerfil = idA, Parametro = "CMP_NUMERO_METAS", TipoParametro = "CANTIDAD" }
        };

        var grupos = IncentivoParametrosMetaPorPerfilAgrupacionHelper.AgruparPorIdPerfil(monetarios, cantidades);

        Assert.Equal(2, grupos.Count);
        var grupoA = grupos.Single(g => g.IdPerfil == idA);
        Assert.Single(grupoA.TramosMeta);
        Assert.Equal(0, grupoA.TramosMeta[0].IndiceTramo);
        Assert.NotNull(grupoA.TramosMeta[0].ValorMonetario);
        Assert.NotNull(grupoA.TramosMeta[0].CantidadPuntos);
        var grupoB = grupos.Single(g => g.IdPerfil == idB);
        Assert.Single(grupoB.TramosMeta);
        Assert.NotNull(grupoB.TramosMeta[0].ValorMonetario);
        Assert.Null(grupoB.TramosMeta[0].CantidadPuntos);
    }

    [Fact]
    public void AgruparPorIdPerfil_ListasVaciasDevuelveListaVacia()
    {
        var grupos = IncentivoParametrosMetaPorPerfilAgrupacionHelper.AgruparPorIdPerfil(
            Array.Empty<ParametroIncentivoDto>(),
            Array.Empty<ParametroIncentivoDto>());
        Assert.Empty(grupos);
    }

    [Fact]
    public void AgruparPorIdPerfil_IdPerfilNuloAgrupaEnUnSoloGrupo()
    {
        var m = new List<ParametroIncentivoDto>
        {
            new() { Id = Guid.NewGuid(), IdPerfil = null, Parametro = "CMP_VALOR_METAS", TipoParametro = "VALOR_MONETARIO" }
        };
        var c = new List<ParametroIncentivoDto>
        {
            new() { Id = Guid.NewGuid(), IdPerfil = null, Parametro = "CMP_NUMERO_METAS", TipoParametro = "CANTIDAD" }
        };

        var grupos = IncentivoParametrosMetaPorPerfilAgrupacionHelper.AgruparPorIdPerfil(m, c);

        Assert.Single(grupos);
        Assert.Null(grupos[0].IdPerfil);
        Assert.Single(grupos[0].TramosMeta);
        Assert.NotNull(grupos[0].TramosMeta[0].ValorMonetario);
        Assert.NotNull(grupos[0].TramosMeta[0].CantidadPuntos);
    }
}
