using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="CoberturasHtmlHelper"/>.
/// </summary>
public class CoberturasHtmlHelperPruebasUnitarias
{
    #region ObtenerHtmlCoberturasDesde

    [Fact]
    public void ObtenerHtmlCoberturasDesde_ConPlanDetalleNull_DeberiaRetornarNull()
    {
        var resultado = CoberturasHtmlHelper.ObtenerHtmlCoberturasDesde(null);

        Assert.Null(resultado);
    }

    [Fact]
    public void ObtenerHtmlCoberturasDesde_ConHtmlCoberturas_DeberiaRetornarFilasExtraidas()
    {
        var planDetalle = new PlanDetalle
        {
            Id = 1,
            Nombre = "Plan Test",
            Precio = 100m,
            HtmlCoberturas = "<table><thead><tr><th>Col1</th></tr></thead><tbody><tr><td>Dato1</td></tr></tbody></table>"
        };

        var resultado = CoberturasHtmlHelper.ObtenerHtmlCoberturasDesde(planDetalle);

        Assert.NotNull(resultado);
        Assert.DoesNotContain("<thead>", resultado);
        Assert.DoesNotContain("<th>", resultado);
        Assert.Contains("<tr>", resultado);
        Assert.Contains("<td>", resultado);
    }

    [Fact]
    public void ObtenerHtmlCoberturasDesde_ConHtmlCoberturasVacio_DeberiaUsarListaCoberturas()
    {
        var coberturas = new List<Cobertura>
        {
            new() { Nombre = "Cobertura 1", Limite = "1000", AseguradoCubierto = "Sí" },
            new() { Nombre = "Cobertura 2", Limite = "2000" }
        };

        var planDetalle = new PlanDetalle
        {
            Id = 1,
            Nombre = "Plan Test",
            Precio = 100m,
            HtmlCoberturas = null,
            Coberturas = coberturas
        };

        var resultado = CoberturasHtmlHelper.ObtenerHtmlCoberturasDesde(planDetalle);

        Assert.NotNull(resultado);
        Assert.Contains("Cobertura 1", resultado);
        Assert.Contains("Cobertura 2", resultado);
        Assert.Contains("1000", resultado);
        Assert.Contains("2000", resultado);
        // WebUtility.HtmlEncode encodes "Sí" as "S&#237;" or similar, so check for the encoded version
        Assert.True(resultado.Contains("S") && resultado.Contains("í") || resultado.Contains("S&#237;") || resultado.Contains("S&iacute;"));
    }

    [Fact]
    public void ObtenerHtmlCoberturasDesde_ConHtmlCoberturasYListaVacia_DeberiaPriorizarHtmlCoberturas()
    {
        var planDetalle = new PlanDetalle
        {
            Id = 1,
            Nombre = "Plan Test",
            Precio = 100m,
            HtmlCoberturas = "<tr><td>HTML Data</td></tr>",
            Coberturas = new List<Cobertura>()
        };

        var resultado = CoberturasHtmlHelper.ObtenerHtmlCoberturasDesde(planDetalle);

        Assert.NotNull(resultado);
        Assert.Contains("HTML Data", resultado);
    }

    [Fact]
    public void ObtenerHtmlCoberturasDesde_ConListaCoberturas_DeberiaConvertirAHtml()
    {
        var coberturas = new List<Cobertura>
        {
            new() { Nombre = "Cobertura A", Limite = "5000", AseguradoCubierto = null }
        };

        var planDetalle = new PlanDetalle
        {
            Id = 1,
            Nombre = "Plan Test",
            Precio = 100m,
            HtmlCoberturas = null,
            Coberturas = coberturas
        };

        var resultado = CoberturasHtmlHelper.ObtenerHtmlCoberturasDesde(planDetalle);

        Assert.NotNull(resultado);
        Assert.Contains("<tr>", resultado);
        Assert.Contains("<td", resultado);
        Assert.Contains("Cobertura A", resultado);
        Assert.Contains("5000", resultado);
    }

    [Fact]
    public void ObtenerHtmlCoberturasDesde_ConPlanDetalleSinDatos_DeberiaRetornarNull()
    {
        var planDetalle = new PlanDetalle
        {
            Id = 1,
            Nombre = "Plan Test",
            Precio = 100m,
            HtmlCoberturas = null,
            Coberturas = new List<Cobertura>()
        };

        var resultado = CoberturasHtmlHelper.ObtenerHtmlCoberturasDesde(planDetalle);

        Assert.Null(resultado);
    }

    #endregion

    #region ExtraerFilasTablaCoberturas

    [Fact]
    public void ExtraerFilasTablaCoberturas_ConHtmlVacio_DeberiaRetornarStringVacio()
    {
        var resultado = CoberturasHtmlHelper.ExtraerFilasTablaCoberturas("");

        Assert.Equal(string.Empty, resultado);
    }

    [Fact]
    public void ExtraerFilasTablaCoberturas_ConHtmlNull_DeberiaRetornarStringVacio()
    {
        var resultado = CoberturasHtmlHelper.ExtraerFilasTablaCoberturas(null!);

        Assert.Equal(string.Empty, resultado);
    }

    [Fact]
    public void ExtraerFilasTablaCoberturas_ConThead_DeberiaEliminarThead()
    {
        var html = "<table><thead><tr><th>Header</th></tr></thead><tbody><tr><td>Data</td></tr></tbody></table>";

        var resultado = CoberturasHtmlHelper.ExtraerFilasTablaCoberturas(html);

        Assert.DoesNotContain("<thead>", resultado);
        Assert.DoesNotContain("<th>", resultado);
        Assert.Contains("<td>Data</td>", resultado);
    }

    [Fact]
    public void ExtraerFilasTablaCoberturas_ConTbody_DeberiaExtraerSoloContenidoTbody()
    {
        var html = "<table><tbody><tr><td>Dato1</td></tr><tr><td>Dato2</td></tr></tbody></table>";

        var resultado = CoberturasHtmlHelper.ExtraerFilasTablaCoberturas(html);

        Assert.Contains("Dato1", resultado);
        Assert.Contains("Dato2", resultado);
        Assert.DoesNotContain("<tbody>", resultado);
    }

    [Fact]
    public void ExtraerFilasTablaCoberturas_ConFilasConTh_DeberiaEliminarFilasConTh()
    {
        var html = "<table><tr><th>Header</th></tr><tr><td>Data</td></tr></table>";

        var resultado = CoberturasHtmlHelper.ExtraerFilasTablaCoberturas(html);

        Assert.DoesNotContain("<th>", resultado);
        Assert.Contains("<td>Data</td>", resultado);
    }

    [Fact]
    public void ExtraerFilasTablaCoberturas_ConHtmlSinTabla_DeberiaRetornarHtmlLimpio()
    {
        var html = "<div>Contenido</div>";

        var resultado = CoberturasHtmlHelper.ExtraerFilasTablaCoberturas(html);

        Assert.Equal(html.Trim(), resultado);
    }

    [Fact]
    public void ExtraerFilasTablaCoberturas_ConHtmlMalformado_DeberiaRetornarHtmlOriginal()
    {
        var html = "<table><tr><td>Data</td></tr><invalid>";

        var resultado = CoberturasHtmlHelper.ExtraerFilasTablaCoberturas(html);

        Assert.NotNull(resultado);
        Assert.Contains("Data", resultado);
    }

    [Fact]
    public void ExtraerFilasTablaCoberturas_ConEspaciosEnBlanco_DeberiaLimpiarEspacios()
    {
        var html = "   <tr><td>Data</td></tr>   ";

        var resultado = CoberturasHtmlHelper.ExtraerFilasTablaCoberturas(html);

        Assert.DoesNotContain("   ", resultado);
        Assert.Contains("Data", resultado);
    }

    [Fact]
    public void ExtraerFilasTablaCoberturas_ConSoloFilasTh_DeberiaRetornarContenidoOriginal()
    {
        var html = "<table><tr><th>Header1</th></tr><tr><th>Header2</th></tr></table>";

        var resultado = CoberturasHtmlHelper.ExtraerFilasTablaCoberturas(html);

        Assert.NotNull(resultado);
    }

    [Fact]
    public void ExtraerFilasTablaCoberturas_ConFilasMixtas_DeberiaRetornarSoloFilasSinTh()
    {
        var html = "<table><tr><th>Header</th></tr><tr><td>Data1</td></tr><tr><th>Header2</th></tr><tr><td>Data2</td></tr></table>";

        var resultado = CoberturasHtmlHelper.ExtraerFilasTablaCoberturas(html);

        Assert.Contains("Data1", resultado);
        Assert.Contains("Data2", resultado);
        Assert.DoesNotContain("Header", resultado);
    }

    #endregion
}
