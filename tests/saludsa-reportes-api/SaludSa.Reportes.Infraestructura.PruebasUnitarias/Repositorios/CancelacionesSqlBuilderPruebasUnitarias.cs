using System.Text.Json;
using Reportes.Infraestructura.Repositorios;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="CancelacionesSqlBuilder"/>.
/// El reporte de cancelaciones consulta solo con LINQ (CancelacionesQueryBuilder);
/// este builder solo expone ObtenerPatronesIdJson para filtros dinámicos.
/// </summary>
public class CancelacionesSqlBuilderPruebasUnitarias
{
    #region ObtenerPatronesIdJson

    [Fact]
    public void ObtenerPatronesIdJson_ConFiltrosNull_DeberiaRetornarListaVacia()
    {
        var resultado = CancelacionesSqlBuilder.ObtenerPatronesIdJson(null);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public void ObtenerPatronesIdJson_ConFiltrosVacios_DeberiaRetornarListaVacia()
    {
        var resultado = CancelacionesSqlBuilder.ObtenerPatronesIdJson(new Dictionary<string, JsonElement>());

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public void ObtenerPatronesIdJson_ConFiltroAgenciaValido_DeberiaRetornarPatronesLike()
    {
        using var doc = JsonDocument.Parse("\"123\"");
        var filtros = new Dictionary<string, JsonElement>
        {
            { "agencia", doc.RootElement.Clone() }
        };

        var resultado = CancelacionesSqlBuilder.ObtenerPatronesIdJson(filtros);

        Assert.NotNull(resultado);
        Assert.True(resultado.Count > 0);
        Assert.Contains("%\"agencia\"", resultado[0]);
    }

    #endregion
}
