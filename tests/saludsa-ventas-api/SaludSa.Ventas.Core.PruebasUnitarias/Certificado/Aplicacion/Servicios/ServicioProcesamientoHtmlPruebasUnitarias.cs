using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioProcesamientoHtml"/>.
/// </summary>
public class ServicioProcesamientoHtmlPruebasUnitarias
{
    private readonly ServicioProcesamientoHtml _servicio = new();

    #region NormalizarHtml - Entradas vacías/null

    /// <summary>
    /// HTML null debería retornar null
    /// </summary>
    [Fact]
    public void NormalizarHtml_HtmlNull_DeberiaRetornarNull()
    {
        var resultado = _servicio.NormalizarHtml(null!);
        Assert.Null(resultado);
    }

    /// <summary>
    /// HTML vacío debería retornar vacío
    /// </summary>
    [Fact]
    public void NormalizarHtml_HtmlVacio_DeberiaRetornarVacio()
    {
        var resultado = _servicio.NormalizarHtml(string.Empty);
        Assert.Equal(string.Empty, resultado);
    }

    #endregion

    #region NormalizarHtml - Limpieza de caracteres escapados

    /// <summary>
    /// Debería reemplazar \\r\\n con saltos de línea reales
    /// </summary>
    [Fact]
    public void NormalizarHtml_ConCaracteresEscapados_DeberiaLimpiar()
    {
        var html = "<p>Hola\\r\\nMundo</p>";
        var resultado = _servicio.NormalizarHtml(html);
        Assert.Contains("Hola\nMundo", resultado);
        Assert.DoesNotContain("\\r\\n", resultado);
    }

    /// <summary>
    /// Debería reemplazar \\\" con comillas simples
    /// </summary>
    [Fact]
    public void NormalizarHtml_ConComillasEscapadas_DeberiaLimpiar()
    {
        var html = "<p style=\\\"color: red;\\\">Texto</p>";
        var resultado = _servicio.NormalizarHtml(html);
        Assert.Contains("\"color: red;\"", resultado);
        Assert.DoesNotContain("\\\"", resultado);
    }

    /// <summary>
    /// Debería reemplazar \\t con tabulación real
    /// </summary>
    [Fact]
    public void NormalizarHtml_ConTabulacionEscapada_DeberiaLimpiar()
    {
        var html = "<p>\\tTexto tabulado</p>";
        var resultado = _servicio.NormalizarHtml(html);
        Assert.Contains("\tTexto tabulado", resultado);
    }

    /// <summary>
    /// Debería colapsar múltiples saltos de línea a máximo 2
    /// </summary>
    [Fact]
    public void NormalizarHtml_ConMultiplesSaltosLinea_DeberiaColapsar()
    {
        var html = "<p>Párrafo 1</p>\n\n\n\n\n<p>Párrafo 2</p>";
        var resultado = _servicio.NormalizarHtml(html);
        Assert.DoesNotContain("\n\n\n", resultado);
    }

    #endregion

    #region NormalizarHtml - Normalización de variables

    /// <summary>
    /// Debería convertir [@variable] a @variable
    /// </summary>
    [Fact]
    public void NormalizarHtml_ConVariableConCorchetes_DeberiaConvertirAFormatoCanonico()
    {
        var html = "<p>[@prmNombres] - [@directorio]/logo.png</p>";
        var resultado = _servicio.NormalizarHtml(html);
        Assert.Equal("<p>@prmNombres - @directorio/logo.png</p>", resultado);
    }

    /// <summary>
    /// Debería mantener variables que ya están en formato canónico
    /// </summary>
    [Fact]
    public void NormalizarHtml_ConVariableSinCorchetes_DeberiaMantenerse()
    {
        var html = "<p>@prmNombres</p>";
        var resultado = _servicio.NormalizarHtml(html);
        Assert.Equal("<p>@prmNombres</p>", resultado);
    }

    /// <summary>
    /// Debería normalizar variables mezcladas (con y sin corchetes)
    /// </summary>
    [Fact]
    public void NormalizarHtml_ConVariablesMezcladas_DeberiaNormalizarTodas()
    {
        var html = "<p>[@prmNombres] y @prmIdentificacion y [@prmPlan]</p>";
        var resultado = _servicio.NormalizarHtml(html);
        Assert.Equal("<p>@prmNombres y @prmIdentificacion y @prmPlan</p>", resultado);
    }

    /// <summary>
    /// Debería hacer trim del HTML resultante
    /// </summary>
    [Fact]
    public void NormalizarHtml_ConEspaciosAlrededor_DeberiaHacerTrim()
    {
        var html = "   <p>Test</p>   ";
        var resultado = _servicio.NormalizarHtml(html);
        Assert.Equal("<p>Test</p>", resultado);
    }

    #endregion

    #region LimpiarVariablesNoReemplazadas

    /// <summary>
    /// HTML null debería retornar null
    /// </summary>
    [Fact]
    public void LimpiarVariablesNoReemplazadas_HtmlNull_DeberiaRetornarNull()
    {
        var resultado = _servicio.LimpiarVariablesNoReemplazadas(null!);
        Assert.Null(resultado);
    }

    /// <summary>
    /// Debería eliminar variables @variable que quedaron sin reemplazar
    /// </summary>
    [Fact]
    public void LimpiarVariablesNoReemplazadas_ConVariablesResidual_DeberiaEliminar()
    {
        var html = "<p>Nombre: @prmNombres</p><p>Ciudad: @prmCiudad</p>";
        var resultado = _servicio.LimpiarVariablesNoReemplazadas(html);
        Assert.Equal("<p>Nombre: </p><p>Ciudad: </p>", resultado);
    }

    /// <summary>
    /// NO debería eliminar @media (palabra reservada CSS)
    /// </summary>
    [Fact]
    public void LimpiarVariablesNoReemplazadas_ConAtMedia_DeberiaPreservar()
    {
        var html = "<style>@media print { body { font-size: 12px; } }</style>";
        var resultado = _servicio.LimpiarVariablesNoReemplazadas(html);
        Assert.Contains("@media", resultado);
    }

    /// <summary>
    /// NO debería eliminar @font de @font-face (palabra reservada CSS).
    /// La regex @\w+ captura @font; el guion y "face" quedan fuera del match.
    /// </summary>
    [Fact]
    public void LimpiarVariablesNoReemplazadas_ConAtFontFace_DeberiaPreservar()
    {
        var html = "<style>@font-face { font-family: 'Arial'; }</style>";
        var resultado = _servicio.LimpiarVariablesNoReemplazadas(html);
        Assert.Contains("@font", resultado);
        Assert.Contains("-face", resultado);
    }

    /// <summary>
    /// NO debería eliminar @keyframes (palabra reservada CSS)
    /// </summary>
    [Fact]
    public void LimpiarVariablesNoReemplazadas_ConAtKeyframes_DeberiaPreservar()
    {
        var html = "<style>@keyframes fade { from { opacity: 0; } }</style>";
        var resultado = _servicio.LimpiarVariablesNoReemplazadas(html);
        Assert.Contains("@keyframes", resultado);
    }

    /// <summary>
    /// NO debería eliminar @import (palabra reservada CSS)
    /// </summary>
    [Fact]
    public void LimpiarVariablesNoReemplazadas_ConAtImport_DeberiaPreservar()
    {
        var html = "<style>@import url('styles.css');</style>";
        var resultado = _servicio.LimpiarVariablesNoReemplazadas(html);
        Assert.Contains("@import", resultado);
    }

    /// <summary>
    /// HTML sin variables debería quedar igual
    /// </summary>
    [Fact]
    public void LimpiarVariablesNoReemplazadas_SinVariables_DeberiaQuedarIgual()
    {
        var html = "<p>Texto normal sin variables</p>";
        var resultado = _servicio.LimpiarVariablesNoReemplazadas(html);
        Assert.Equal(html, resultado);
    }

    #endregion

    #region CorregirTablaFirmas

    /// <summary>
    /// HTML null debería retornar null
    /// </summary>
    [Fact]
    public void CorregirTablaFirmas_HtmlNull_DeberiaRetornarNull()
    {
        var resultado = _servicio.CorregirTablaFirmas(null!);
        Assert.Null(resultado);
    }

    /// <summary>
    /// HTML sin tabla de firmas debería quedar igual
    /// </summary>
    [Fact]
    public void CorregirTablaFirmas_SinTablaFirmas_DeberiaQuedarIgual()
    {
        var html = "<table><tr><td>Normal</td></tr></table>";
        var resultado = _servicio.CorregirTablaFirmas(html);
        Assert.Equal(html, resultado);
    }

    /// <summary>
    /// HTML sin texto "Seguros Atlántida" debería quedar igual
    /// </summary>
    [Fact]
    public void CorregirTablaFirmas_SinSegurosAtlantida_DeberiaQuedarIgual()
    {
        var html = "<table><tr><td>Asegurado</td></tr></table>";
        var resultado = _servicio.CorregirTablaFirmas(html);
        Assert.Equal(html, resultado);
    }

    /// <summary>
    /// Debería reemplazar width: 13px por width: 50px en tabla de firmas
    /// </summary>
    [Fact]
    public void CorregirTablaFirmas_ConWidth13px_DeberiaReemplazar()
    {
        var html = @"<table><tr><td style='width: 13px'>Seguros Atlántida</td><td>Asegurado</td></tr></table>";
        var resultado = _servicio.CorregirTablaFirmas(html);
        Assert.Contains("width: 50px", resultado);
        Assert.DoesNotContain("width: 13px", resultado);
    }

    /// <summary>
    /// Debería reemplazar width: 25px por width: 50px en tabla de firmas
    /// </summary>
    [Fact]
    public void CorregirTablaFirmas_ConWidth25px_DeberiaReemplazar()
    {
        var html = @"<table><tr><td style='width: 25px'>Seguros Atlántida</td><td>Asegurado</td></tr></table>";
        var resultado = _servicio.CorregirTablaFirmas(html);
        Assert.Contains("width: 50px", resultado);
        Assert.DoesNotContain("width: 25px", resultado);
    }

    #endregion

    #region Escenario integrado

    /// <summary>
    /// Un HTML crudo real debería pasar por limpieza de escapados + normalización de variables
    /// </summary>
    [Fact]
    public void NormalizarHtml_EscenarioCompleto_DeberiaLimpiarYNormalizar()
    {
        var htmlCrudo = "\\r\\n<p>Nombre: [@prmNombres]</p>\\r\\n<img src=\\\"[@directorio]/logo.png\\\">\\r\\n";
        var resultado = _servicio.NormalizarHtml(htmlCrudo);

        Assert.DoesNotContain("\\r\\n", resultado);
        Assert.DoesNotContain("\\\"", resultado);
        Assert.DoesNotContain("[@", resultado);
        Assert.Contains("@prmNombres", resultado);
        Assert.Contains("@directorio", resultado);
    }

    #endregion
}
