using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="CoberturasHtmlHelper"/>.
/// </summary>
public class CoberturasHtmlHelperPruebasUnitarias
{
    [Fact]
    public void ObtenerHtmlCoberturasDesde_ConPlanNull_DeberiaRetornarNull()
    {
        var resultado = CoberturasHtmlHelper.ObtenerHtmlCoberturasDesde(null);
        Assert.Null(resultado);
    }

    [Fact]
    public void ObtenerHtmlCoberturasDesde_ConHtmlCoberturasNoVacio_DeberiaExtraerFilas()
    {
        var html = "<thead><tr><th>Col</th></tr></thead><tbody><tr><td>A</td><td>B</td></tr></tbody>";
        var plan = new PlanDetalle
        {
            Id = 1,
            Nombre = "Plan Test",
            HtmlCoberturas = html,
            Coberturas = new List<Cobertura>()
        };

        var resultado = CoberturasHtmlHelper.ObtenerHtmlCoberturasDesde(plan);

        Assert.NotNull(resultado);
        Assert.DoesNotContain("<thead>", resultado, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("<tr>", resultado, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("<td>", resultado, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ObtenerHtmlCoberturasDesde_ConCoberturasNoVacias_DeberiaConvertirAHtml()
    {
        var coberturas = new List<Cobertura>
        {
            new() { Nombre = "Cobertura A", Limite = "100", AseguradoCubierto = "Si" },
            new() { Nombre = "Cobertura B", Limite = "200", AseguradoCubierto = null }
        };
        var plan = new PlanDetalle
        {
            Id = 1,
            Nombre = "Plan",
            Coberturas = coberturas,
            HtmlCoberturas = null
        };

        var resultado = CoberturasHtmlHelper.ObtenerHtmlCoberturasDesde(plan);

        Assert.NotNull(resultado);
        Assert.Contains("<tr>", resultado, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Cobertura A", resultado);
        Assert.Contains("Cobertura B", resultado);
        Assert.Contains("100", resultado);
        Assert.Contains("200", resultado);
        // Valor sin tilde para evitar diferencias de HtmlEncode entre entornos (ej. "í" -> &#237; en CI)
        Assert.Contains("Si", resultado);
    }

    [Fact]
    public void ObtenerHtmlCoberturasDesde_ConCoberturasVaciasYSinHtml_DeberiaRetornarNull()
    {
        var plan = new PlanDetalle
        {
            Id = 1,
            Nombre = "Plan",
            Coberturas = new List<Cobertura>(),
            HtmlCoberturas = null
        };

        var resultado = CoberturasHtmlHelper.ObtenerHtmlCoberturasDesde(plan);

        Assert.Null(resultado);
    }

    [Fact]
    public void ObtenerHtmlCoberturasDesde_ConHtmlCoberturasVacioYCoberturasConElementos_DeberiaUsarListaCoberturas()
    {
        var plan = new PlanDetalle
        {
            Id = 1,
            Nombre = "Plan",
            HtmlCoberturas = "",
            Coberturas = new List<Cobertura> { new() { Nombre = "X", Limite = "1" } }
        };

        var resultado = CoberturasHtmlHelper.ObtenerHtmlCoberturasDesde(plan);

        Assert.NotNull(resultado);
        Assert.Contains("X", resultado);
        Assert.Contains("1", resultado);
    }

    [Fact]
    public void ExtraerFilasTablaCoberturas_ConHtmlVacio_DeberiaRetornarVacio()
    {
        var resultado = CoberturasHtmlHelper.ExtraerFilasTablaCoberturas("");
        Assert.Equal(string.Empty, resultado);
    }

    [Fact]
    public void ExtraerFilasTablaCoberturas_ConHtmlNull_DeberiaRetornarVacio()
    {
        var resultado = CoberturasHtmlHelper.ExtraerFilasTablaCoberturas(null!);
        Assert.Equal(string.Empty, resultado);
    }

    [Fact]
    public void ExtraerFilasTablaCoberturas_ConTheadYTbody_DeberiaEliminarTheadYDejarFilas()
    {
        var html = "<table><thead><tr><th>Nombre</th><th>Límite</th></tr></thead><tbody><tr><td>Dato1</td><td>100</td></tr><tr><td>Dato2</td><td>200</td></tr></tbody></table>";
        var resultado = CoberturasHtmlHelper.ExtraerFilasTablaCoberturas(html);

        Assert.DoesNotContain("<thead>", resultado, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Dato1", resultado);
        Assert.Contains("Dato2", resultado);
        Assert.Contains("<tr>", resultado, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ExtraerFilasTablaCoberturas_ConSoloFilasTr_DeberiaConservarFilasSinTh()
    {
        var html = "<tr><th>Header</th></tr><tr><td>Celda</td></tr>";
        var resultado = CoberturasHtmlHelper.ExtraerFilasTablaCoberturas(html);

        Assert.Contains("Celda", resultado);
        Assert.DoesNotContain("<th>", resultado, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ObtenerHtmlCoberturasDesde_ConCoberturaConCaracteresEspeciales_DeberiaCodificarHtml()
    {
        var coberturas = new List<Cobertura>
        {
            new() { Nombre = "Cobertura <script>", Limite = "100 & 200", AseguradoCubierto = null }
        };
        var plan = new PlanDetalle
        {
            Id = 1,
            Nombre = "Plan",
            Coberturas = coberturas,
            HtmlCoberturas = null
        };

        var resultado = CoberturasHtmlHelper.ObtenerHtmlCoberturasDesde(plan);

        Assert.NotNull(resultado);
        Assert.Contains("&lt;script&gt;", resultado);
        Assert.Contains("100 &amp; 200", resultado);
    }
}
