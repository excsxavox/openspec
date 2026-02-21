using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioMarcaAgua"/>.
/// </summary>
public class ServicioMarcaAguaPruebasUnitarias
{
    private readonly ServicioMarcaAgua _servicio = new();
    private const string URL_MARCA_AGUA = "https://cdn.saludsa.com/marca-agua.png";

    #region ReemplazarNumeroCertificado - Entradas vacías/null

    /// <summary>
    /// HTML null debería retornar null
    /// </summary>
    [Fact]
    public void ReemplazarNumeroCertificado_HtmlNull_DeberiaRetornarNull()
    {
        var resultado = _servicio.ReemplazarNumeroCertificado(null!, "CERT-001");
        Assert.Null(resultado);
    }

    /// <summary>
    /// NumeroCertificado null debería retornar HTML sin cambios
    /// </summary>
    [Fact]
    public void ReemplazarNumeroCertificado_NumeroCertificadoNull_DeberiaRetornarHtmlSinCambios()
    {
        var html = "<p>Nro. de Certificado: __________</p>";
        var resultado = _servicio.ReemplazarNumeroCertificado(html, null);
        Assert.Equal(html, resultado);
    }

    /// <summary>
    /// NumeroCertificado vacío debería retornar HTML sin cambios
    /// </summary>
    [Fact]
    public void ReemplazarNumeroCertificado_NumeroCertificadoVacio_DeberiaRetornarHtmlSinCambios()
    {
        var html = "<p>Nro. de Certificado: __________</p>";
        var resultado = _servicio.ReemplazarNumeroCertificado(html, "   ");
        Assert.Equal(html, resultado);
    }

    #endregion

    #region ReemplazarNumeroCertificado - Patrones de reemplazo

    /// <summary>
    /// Debería reemplazar "Nro. de Certificado: __________"
    /// </summary>
    [Fact]
    public void ReemplazarNumeroCertificado_PatronConPuntoYEspacio_DeberiaReemplazar()
    {
        var html = "<td>Nro. de Certificado: __________</td>";
        var resultado = _servicio.ReemplazarNumeroCertificado(html, "CERT-001");
        Assert.Equal("<td>Nro. de Certificado: CERT-001</td>", resultado);
    }

    /// <summary>
    /// Debería reemplazar "Nro. de Certificado:__________" (sin espacio)
    /// </summary>
    [Fact]
    public void ReemplazarNumeroCertificado_PatronConPuntoSinEspacio_DeberiaReemplazar()
    {
        var html = "<td>Nro. de Certificado:__________</td>";
        var resultado = _servicio.ReemplazarNumeroCertificado(html, "CERT-002");
        Assert.Equal("<td>Nro. de Certificado: CERT-002</td>", resultado);
    }

    /// <summary>
    /// Debería reemplazar "N° de Certificado: __________"
    /// </summary>
    [Fact]
    public void ReemplazarNumeroCertificado_PatronConGrado_DeberiaReemplazar()
    {
        var html = "<td>N° de Certificado: __________</td>";
        var resultado = _servicio.ReemplazarNumeroCertificado(html, "CERT-003");
        Assert.Equal("<td>Nro. de Certificado: CERT-003</td>", resultado);
    }

    /// <summary>
    /// Debería reemplazar "No. de Certificado: __________"
    /// </summary>
    [Fact]
    public void ReemplazarNumeroCertificado_PatronConNo_DeberiaReemplazar()
    {
        var html = "<td>No. de Certificado: __________</td>";
        var resultado = _servicio.ReemplazarNumeroCertificado(html, "CERT-004");
        Assert.Equal("<td>Nro. de Certificado: CERT-004</td>", resultado);
    }

    /// <summary>
    /// HTML sin patrón de certificado debería quedar igual
    /// </summary>
    [Fact]
    public void ReemplazarNumeroCertificado_SinPatron_DeberiaQuedarIgual()
    {
        var html = "<p>Texto sin número de certificado</p>";
        var resultado = _servicio.ReemplazarNumeroCertificado(html, "CERT-005");
        Assert.Equal(html, resultado);
    }

    #endregion

    #region AplicarMarcaAguaSiCorresponde - Entradas vacías/null

    /// <summary>
    /// HTML null debería retornar null
    /// </summary>
    [Fact]
    public void AplicarMarcaAgua_HtmlNull_DeberiaRetornarNull()
    {
        var resultado = _servicio.AplicarMarcaAguaSiCorresponde(null!, true, URL_MARCA_AGUA);
        Assert.Null(resultado);
    }

    /// <summary>
    /// HTML vacío debería retornar vacío
    /// </summary>
    [Fact]
    public void AplicarMarcaAgua_HtmlVacio_DeberiaRetornarVacio()
    {
        var resultado = _servicio.AplicarMarcaAguaSiCorresponde(string.Empty, true, URL_MARCA_AGUA);
        Assert.Equal(string.Empty, resultado);
    }

    #endregion

    #region AplicarMarcaAguaSiCorresponde - Lógica de reimpresión

    /// <summary>
    /// Primera generación (no reimpresión) NO debería agregar marca de agua
    /// </summary>
    [Fact]
    public void AplicarMarcaAgua_NoEsReimpresion_NoDeberiaAgregarMarcaAgua()
    {
        var html = "<html><head></head><body><p>Contenido</p></body></html>";
        var resultado = _servicio.AplicarMarcaAguaSiCorresponde(html, false, URL_MARCA_AGUA);

        Assert.DoesNotContain("marca-agua-preventa", resultado);
        Assert.DoesNotContain(URL_MARCA_AGUA, resultado);
        Assert.Equal(html, resultado);
    }

    /// <summary>
    /// Reimpresión SÍ debería agregar marca de agua
    /// </summary>
    [Fact]
    public void AplicarMarcaAgua_EsReimpresion_DeberiaAgregarMarcaAgua()
    {
        var html = "<html><head></head><body><p>Contenido</p></body></html>";
        var resultado = _servicio.AplicarMarcaAguaSiCorresponde(html, true, URL_MARCA_AGUA);

        Assert.Contains("marca-agua-preventa", resultado);
        Assert.Contains(URL_MARCA_AGUA, resultado);
    }

    /// <summary>
    /// Endpoint /generar-desde-venta: siempre sin marca de agua (esReimpresion = false)
    /// </summary>
    [Fact]
    public void AplicarMarcaAgua_FlujoGenerarDesdeVenta_SiempreSinMarcaAgua()
    {
        var html = "<html><head></head><body><p>Certificado desde venta</p></body></html>";
        var resultado = _servicio.AplicarMarcaAguaSiCorresponde(html, false, URL_MARCA_AGUA);

        Assert.DoesNotContain("marca-agua-preventa", resultado);
        Assert.Equal(html, resultado);
    }

    /// <summary>
    /// Endpoint /generar primera vez: sin marca de agua (esReimpresion = false)
    /// </summary>
    [Fact]
    public void AplicarMarcaAgua_FlujoGenerarPrimeraVez_SinMarcaAgua()
    {
        var html = "<html><head></head><body><p>Certificado primera generación</p></body></html>";
        var resultado = _servicio.AplicarMarcaAguaSiCorresponde(html, false, URL_MARCA_AGUA);

        Assert.DoesNotContain("marca-agua-preventa", resultado);
        Assert.Equal(html, resultado);
    }

    /// <summary>
    /// Endpoint /generar con certificado existente: con marca de agua (esReimpresion = true)
    /// </summary>
    [Fact]
    public void AplicarMarcaAgua_FlujoGenerarConCertificadoExistente_ConMarcaAgua()
    {
        var html = "<html><head></head><body><p>Certificado reimpresión</p></body></html>";
        var resultado = _servicio.AplicarMarcaAguaSiCorresponde(html, true, URL_MARCA_AGUA);

        Assert.Contains("marca-agua-preventa", resultado);
        Assert.Contains(URL_MARCA_AGUA, resultado);
    }

    #endregion

    #region AplicarMarcaAguaSiCorresponde - URL marca de agua vacía

    /// <summary>
    /// URL de marca de agua vacía no debería agregar marca de agua aunque sea reimpresión
    /// </summary>
    [Fact]
    public void AplicarMarcaAgua_UrlMarcaAguaVacia_NoDeberiaAgregar()
    {
        var html = "<html><head></head><body><p>Contenido</p></body></html>";
        var resultado = _servicio.AplicarMarcaAguaSiCorresponde(html, true, "");
        Assert.Equal(html, resultado);
    }

    #endregion

    #region AplicarMarcaAguaSiCorresponde - Inserción de CSS e imagen

    /// <summary>
    /// Debería insertar el CSS en el head cuando es reimpresión
    /// </summary>
    [Fact]
    public void AplicarMarcaAgua_ConHead_DeberiaInsertarCssEnHead()
    {
        var html = "<html><head></head><body><p>Contenido</p></body></html>";
        var resultado = _servicio.AplicarMarcaAguaSiCorresponde(html, true, URL_MARCA_AGUA);

        Assert.Contains("<head>", resultado);
        Assert.Contains("<style>", resultado);
        Assert.Contains(".marca-agua-preventa", resultado);
    }

    /// <summary>
    /// Debería insertar la imagen después del body cuando es reimpresión
    /// </summary>
    [Fact]
    public void AplicarMarcaAgua_ConBody_DeberiaInsertarImgDespuesDeBody()
    {
        var html = "<html><head></head><body><p>Contenido</p></body></html>";
        var resultado = _servicio.AplicarMarcaAguaSiCorresponde(html, true, URL_MARCA_AGUA);

        Assert.Contains($"<img src=\"{URL_MARCA_AGUA}\"", resultado);
        Assert.Contains("class=\"marca-agua-preventa\"", resultado);
    }

    /// <summary>
    /// HTML sin head pero con html debería agregar un head con el CSS cuando es reimpresión
    /// </summary>
    [Fact]
    public void AplicarMarcaAgua_SinHead_DeberiaCrearHeadConCss()
    {
        var html = "<html><body><p>Contenido</p></body></html>";
        var resultado = _servicio.AplicarMarcaAguaSiCorresponde(html, true, URL_MARCA_AGUA);

        Assert.Contains("<head>", resultado);
        Assert.Contains("<style>", resultado);
    }

    /// <summary>
    /// HTML sin html ni head debería anteponer el CSS cuando es reimpresión
    /// </summary>
    [Fact]
    public void AplicarMarcaAgua_SinHtmlNiHead_DeberiaAnteponerCss()
    {
        var html = "<p>Contenido simple</p>";
        var resultado = _servicio.AplicarMarcaAguaSiCorresponde(html, true, URL_MARCA_AGUA);

        Assert.Contains("<style>", resultado);
        Assert.Contains("Contenido simple", resultado);
    }

    #endregion
}
