using System.Text.Json;
using Reportes.Aplicacion.Contratos;
using Reportes.Infraestructura.Helpers;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="ExportarDetalleIncentivosInternacionalJsonHelper"/>.
/// </summary>
public class ExportarDetalleIncentivosInternacionalJsonHelperPruebasUnitarias
{
    [Fact]
    public void ExtraerElementosArregloDatos_ConRaizArreglo_DeberiaEnumerarElementos()
    {
        using var doc = JsonDocument.Parse("""[{"a":1},{"a":2}]""");
        var lista = ExportarDetalleIncentivosInternacionalJsonHelper.ExtraerElementosArregloDatos(doc.RootElement);

        Assert.Equal(2, lista.Count);
    }

    [Fact]
    public void ExtraerElementosArregloDatos_ConPropiedadDatosArreglo_DeberiaEnumerarElementos()
    {
        using var doc = JsonDocument.Parse("""{"datos":[{"x":1}]}""");
        var lista = ExportarDetalleIncentivosInternacionalJsonHelper.ExtraerElementosArregloDatos(doc.RootElement);

        Assert.Single(lista);
    }

    [Fact]
    public void ExtraerElementosArregloDatos_ConObjetoSinArreglo_DeberiaLanzarArgumentException()
    {
        using var doc = JsonDocument.Parse("""{"datos":"no-es-arreglo"}""");

        Assert.Throws<ArgumentException>(() =>
            ExportarDetalleIncentivosInternacionalJsonHelper.ExtraerElementosArregloDatos(doc.RootElement));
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

        var id = ExportarDetalleIncentivosInternacionalJsonHelper.ObtenerSponsorIdParaCabecera(request);

        Assert.Equal("42", id);
    }

    [Fact]
    public void MaterializarElementosDetalleDesdeTextoJson_ConFragmentosVacios_DeberiaRetornarNulos()
    {
        var docs = new List<JsonDocument>();
        var resultado = ExportarDetalleIncentivosInternacionalJsonHelper.MaterializarElementosDetalleDesdeTextoJson(
            new string?[] { null, "", "   " },
            docs);

        Assert.Equal(3, resultado.Length);
        Assert.All(resultado, r => Assert.Null(r));
        Assert.Empty(docs);
    }
}
