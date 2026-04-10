using System.Text.Json;
using Reportes.Aplicacion.Contratos;
using Reportes.Infraestructura.Helpers;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="ExportarDetalleIncentivosPuntosJsonHelper"/>.
/// </summary>
public class ExportarDetalleIncentivosPuntosJsonHelperPruebasUnitarias
{
    [Fact]
    public void ExtraerElementosArregloDatos_ConRaizArreglo_DeberiaEnumerarElementos()
    {
        using var doc = JsonDocument.Parse("""[{"a":1},{"a":2}]""");
        var lista = ExportarDetalleIncentivosPuntosJsonHelper.ExtraerElementosArregloDatos(doc.RootElement);

        Assert.Equal(2, lista.Count);
    }

    [Fact]
    public void ExtraerElementosArregloDatos_ConPropiedadDatosArreglo_DeberiaEnumerarElementos()
    {
        using var doc = JsonDocument.Parse("""{"datos":[{"x":1}]}""");
        var lista = ExportarDetalleIncentivosPuntosJsonHelper.ExtraerElementosArregloDatos(doc.RootElement);

        Assert.Single(lista);
    }

    [Fact]
    public void ExtraerElementosArregloDatos_ConObjetoSinArreglo_DeberiaLanzarArgumentException()
    {
        using var doc = JsonDocument.Parse("""{"datos":"no-es-arreglo"}""");

        Assert.Throws<ArgumentException>(() =>
            ExportarDetalleIncentivosPuntosJsonHelper.ExtraerElementosArregloDatos(doc.RootElement));
    }

    [Fact]
    public void ObtenerSponsorIdParaCabecera_ConSponsorIdEnRequest_DeberiaRetornarEseValor()
    {
        var filtros = JsonSerializer.SerializeToElement(new { });
        var request = new ExportarReporteRequest(
            ExportType.Excel,
            "r",
            "f.xlsx",
            filtros,
            SponsorId: " 42 ");

        var id = ExportarDetalleIncentivosPuntosJsonHelper.ObtenerSponsorIdParaCabecera(request);

        Assert.Equal("42", id);
    }

    [Fact]
    public void MaterializarElementosDetalleDesdeTextoJson_ConFragmentosVacios_DeberiaRetornarNulos()
    {
        var docs = new List<JsonDocument>();
        var resultado = ExportarDetalleIncentivosPuntosJsonHelper.MaterializarElementosDetalleDesdeTextoJson(
            new string?[] { null, "", "   " },
            docs);

        Assert.Equal(3, resultado.Length);
        Assert.All(resultado, r => Assert.Null(r));
        Assert.Empty(docs);
    }

    [Fact]
    public void ResolverYExpandirColumnasCatalogo_ConMultiplicadorEnReferenciasCatalogo_DeberiaUsarValorYFijar()
    {
        using var doc = JsonDocument.Parse(
            """
            {
              "referenciasCatalogo": [
                { "id": "46", "nombre": "HOGAR PROTEGIDO", "tipoParametro": "AGRUPACION_POR_GRUPO_PRODUCTO", "multiplicador": 2.00 },
                { "id": "3", "nombre": "Familia Protegida", "tipoParametro": "AGRUPACION_POR_PRODUCTO", "multiplicador": 1.00 }
              ],
              "detallePorPlan": []
            }
            """);

        var columnas = ExportarDetalleIncentivosPuntosJsonHelper.ResolverYExpandirColumnasCatalogo(
            new JsonElement?[] { doc.RootElement },
            usarInformeGerente: false);

        Assert.Equal(2, columnas.Count);
        Assert.Equal("46", columnas[0].IdCatalogo);
        Assert.Equal(2, columnas[0].MultiplicadorPuntosParaEtiqueta);
        Assert.True(columnas[0].MultiplicadorFijadoPorReferenciasCatalogo);
        Assert.Equal("3", columnas[1].IdCatalogo);
        Assert.Equal(1, columnas[1].MultiplicadorPuntosParaEtiqueta);
        Assert.True(columnas[1].MultiplicadorFijadoPorReferenciasCatalogo);
    }
}
