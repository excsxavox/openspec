using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="GenerarCertificadoCasoDeUso"/>.
/// </summary>
public class GenerarCertificadoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServicioAffinityApi> _mockServicioAffinity;
    private readonly Mock<ICatalogoCertificadosServicio> _mockCatalogoCertificados;
    private readonly Mock<IServicioImagenes> _mockServicioImagenes;
    private readonly Mock<IServicioProcesamientoHtml> _mockServicioProcesamientoHtml;
    private readonly Mock<IServicioMarcaAgua> _mockServicioMarcaAgua;
    private readonly Mock<IServicioReemplazoVariables> _mockServicioReemplazoVariables;
    private readonly Mock<ILoggerPort> _mockLogger;

    public GenerarCertificadoCasoDeUsoPruebasUnitarias()
    {
        _mockServicioAffinity = new Mock<IServicioAffinityApi>();
        _mockCatalogoCertificados = new Mock<ICatalogoCertificadosServicio>();
        _mockServicioImagenes = new Mock<IServicioImagenes>();
        _mockServicioProcesamientoHtml = new Mock<IServicioProcesamientoHtml>();
        _mockServicioMarcaAgua = new Mock<IServicioMarcaAgua>();
        _mockServicioReemplazoVariables = new Mock<IServicioReemplazoVariables>();
        _mockLogger = new Mock<ILoggerPort>();

        _mockServicioImagenes
            .Setup(s => s.ObtenerUrlBaseCdn())
            .Returns("https://cdn.example.com");
        _mockServicioImagenes
            .Setup(s => s.ObtenerUrlMarcaAgua())
            .Returns("https://cdn.example.com/marca.png");
        _mockServicioImagenes
            .Setup(s => s.ProcesarImagenesEnHtmlAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string html, CancellationToken _) => html);

        _mockServicioProcesamientoHtml
            .Setup(s => s.NormalizarHtml(It.IsAny<string>()))
            .Returns((string html) => html);
        _mockServicioProcesamientoHtml
            .Setup(s => s.LimpiarVariablesNoReemplazadas(It.IsAny<string>()))
            .Returns((string html) => html);
        _mockServicioProcesamientoHtml
            .Setup(s => s.CorregirTablaFirmas(It.IsAny<string>()))
            .Returns((string html) => html);

        _mockServicioMarcaAgua
            .Setup(s => s.ReemplazarNumeroCertificado(It.IsAny<string>(), It.IsAny<string?>()))
            .Returns((string html, string? _) => html);
        _mockServicioMarcaAgua
            .Setup(s => s.AplicarMarcaAguaSiCorresponde(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string>()))
            .Returns((string html, string? _, string __) => html);

        _mockServicioReemplazoVariables
            .Setup(s => s.ReemplazarVariables(It.IsAny<string>(), It.IsAny<CatalogoCompleto>(), It.IsAny<GenerarCertificadoRequest>()))
            .Returns((string html, CatalogoCompleto _, GenerarCertificadoRequest __) => html);
    }

    private GenerarCertificadoCasoDeUso CrearCasoDeUso() =>
        new(
            _mockServicioAffinity.Object,
            _mockCatalogoCertificados.Object,
            _mockServicioImagenes.Object,
            _mockServicioProcesamientoHtml.Object,
            _mockServicioMarcaAgua.Object,
            _mockServicioReemplazoVariables.Object,
            _mockLogger.Object);

    private static GenerarCertificadoRequest CrearRequestBasico() =>
        new(
            idEmpresa: 1,
            idTipoCliente: 1,
            idPlan: 100,
            idTipoPago: 1,
            IdGrupoProducto: 1);

    private static CatalogoCompleto CrearCatalogoConVariables(params string[] codigosVariables)
    {
        var variables = codigosVariables.Select((c, i) => new CatalogoVariable
        {
            CodigoVariable = c,
            EstaActiva = true,
            Orden = i + 1
        }).ToList();

        return new CatalogoCompleto
        {
            Codigo = "CERTIFICADOS",
            Variables = variables
        };
    }

    private void ConfigurarPlantillas(params string[] plantillasHtml)
    {
        _mockServicioAffinity
            .Setup(s => s.ObtenerPlantillasCertificadoAsync(
                It.IsAny<long>(), It.IsAny<long>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(plantillasHtml.ToList());
    }

    private void ConfigurarCatalogo(CatalogoCompleto catalogo)
    {
        _mockCatalogoCertificados
            .Setup(s => s.ObtenerCatalogoAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(catalogo);
    }

    #region Constructor null checks

    /// <summary>
    /// Verifica que lance excepción cuando catalogoCertificadosServicio es null.
    /// </summary>
    [Fact]
    public void Constructor_ConCatalogoCertificadosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new GenerarCertificadoCasoDeUso(
                _mockServicioAffinity.Object, null!,
                _mockServicioImagenes.Object,
                _mockServicioProcesamientoHtml.Object,
                _mockServicioMarcaAgua.Object,
                _mockServicioReemplazoVariables.Object,
                _mockLogger.Object));
        Assert.Equal("catalogoCertificadosServicio", ex.ParamName);
    }

    /// <summary>
    /// Verifica que lance excepción cuando loggerEventGrid es null.
    /// </summary>
    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new GenerarCertificadoCasoDeUso(
                _mockServicioAffinity.Object,
                _mockCatalogoCertificados.Object,
                _mockServicioImagenes.Object,
                _mockServicioProcesamientoHtml.Object,
                _mockServicioMarcaAgua.Object,
                _mockServicioReemplazoVariables.Object,
                null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    /// <summary>
    /// Verifica que el constructor no lance excepción con parámetros válidos.
    /// </summary>
    [Fact]
    public void Constructor_ConParametrosValidos_NoDeberiaLanzarExcepcion()
    {
        var casoDeUso = CrearCasoDeUso();
        Assert.NotNull(casoDeUso);
    }

    #endregion

    #region EjecutarAsync - flujos de fallo temprano

    /// <summary>
    /// Cuando no hay plantillas (null), debería retornar fallo.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinPlantillas_DeberiaRetornarFallo()
    {
        var casoDeUso = CrearCasoDeUso();

        _mockServicioAffinity
            .Setup(s => s.ObtenerPlantillasCertificadoAsync(
                It.IsAny<long>(), It.IsAny<long>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((List<string>?)null);

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsFallido);
        Assert.Contains("plantillas", resultado.Error, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Cuando la lista de plantillas está vacía, debería retornar fallo.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_PlantillasVacias_DeberiaRetornarFallo()
    {
        var casoDeUso = CrearCasoDeUso();

        _mockServicioAffinity
            .Setup(s => s.ObtenerPlantillasCertificadoAsync(
                It.IsAny<long>(), It.IsAny<long>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string>());

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsFallido);
    }

    /// <summary>
    /// Cuando el catálogo de variables es null, debería retornar fallo.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_CatalogoNull_DeberiaRetornarFallo()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<html><body>Test</body></html>");

        _mockCatalogoCertificados
            .Setup(s => s.ObtenerCatalogoAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((CatalogoCompleto?)null);

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsFallido);
        Assert.Contains("catálogo", resultado.Error, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Cuando el catálogo tiene cero variables, debería retornar fallo.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_CatalogoSinVariables_DeberiaRetornarFallo()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<html><body>Test</body></html>");
        ConfigurarCatalogo(new CatalogoCompleto { Variables = new List<CatalogoVariable>() });

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsFallido);
    }

    /// <summary>
    /// Cuando ObtenerPlantillasAsync lanza excepción, debería retornar fallo y loguear.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ExcepcionEnPlantillas_DeberiaRetornarFallo()
    {
        var casoDeUso = CrearCasoDeUso();

        _mockServicioAffinity
            .Setup(s => s.ObtenerPlantillasCertificadoAsync(
                It.IsAny<long>(), It.IsAny<long>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error al generar certificado", resultado.Error);
        _mockLogger.Verify(l => l.Error(It.IsAny<string>(), It.IsAny<Exception>()), Times.AtLeastOnce);
    }

    /// <summary>
    /// Cuando ObtenerCatalogoAsync lanza excepción, debería capturarla y retornar fallo.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ExcepcionEnCatalogo_DeberiaRetornarFallo()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<html><body>Test</body></html>");

        _mockCatalogoCertificados
            .Setup(s => s.ObtenerCatalogoAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error catálogo"));

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsFallido);
    }

    #endregion

    #region EjecutarAsync - flujo exitoso

    /// <summary>
    /// Con plantilla simple y catálogo válido, debería retornar éxito.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_FlujoExitoso_DeberiaRetornarExito()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<html><body><p>Hola</p></body></html>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with { NombresCompletos = "Juan Perez" };

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Single(resultado.Valor!.PlantillasHtml);
        Assert.Equal(1, resultado.Valor.TotalPlantillas);
    }

    /// <summary>
    /// Con múltiples plantillas, debería procesarlas todas.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_MultiplesPlantillas_DeberiaRetornarTodas()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas(
            "<html><body>Página 1</body></html>",
            "<html><body>Página 2</body></html>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsExitoso);
        Assert.Equal(2, resultado.Valor!.TotalPlantillas);
        Assert.Equal(2, resultado.Valor.PlantillasHtml.Count);
    }

    #endregion

    #region Pipeline de procesamiento - verificar invocaciones

    /// <summary>
    /// Debería invocar NormalizarHtml para cada plantilla.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_DeberiaInvocarNormalizarHtml()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>Test</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        await casoDeUso.EjecutarAsync(CrearRequestBasico());

        _mockServicioProcesamientoHtml.Verify(
            s => s.NormalizarHtml(It.IsAny<string>()), Times.Once);
    }

    /// <summary>
    /// Debería invocar ReemplazarVariables para cada plantilla.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_DeberiaInvocarReemplazarVariables()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>Test</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        await casoDeUso.EjecutarAsync(CrearRequestBasico());

        _mockServicioReemplazoVariables.Verify(
            s => s.ReemplazarVariables(It.IsAny<string>(), It.IsAny<CatalogoCompleto>(), It.IsAny<GenerarCertificadoRequest>()), 
            Times.Once);
    }

    /// <summary>
    /// Debería invocar ReemplazarNumeroCertificado para cada plantilla.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_DeberiaInvocarReemplazarNumeroCertificado()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>Test</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with { NumeroCertificado = "CERT-001" };
        await casoDeUso.EjecutarAsync(request);

        _mockServicioMarcaAgua.Verify(
            s => s.ReemplazarNumeroCertificado(It.IsAny<string>(), "CERT-001"), Times.Once);
    }

    /// <summary>
    /// Debería invocar CorregirTablaFirmas para cada plantilla.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_DeberiaInvocarCorregirTablaFirmas()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>Test</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        await casoDeUso.EjecutarAsync(CrearRequestBasico());

        _mockServicioProcesamientoHtml.Verify(
            s => s.CorregirTablaFirmas(It.IsAny<string>()), Times.Once);
    }

    /// <summary>
    /// Debería invocar LimpiarVariablesNoReemplazadas para cada plantilla.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_DeberiaInvocarLimpiarVariablesNoReemplazadas()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>Test</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        await casoDeUso.EjecutarAsync(CrearRequestBasico());

        _mockServicioProcesamientoHtml.Verify(
            s => s.LimpiarVariablesNoReemplazadas(It.IsAny<string>()), Times.Once);
    }

    /// <summary>
    /// Debería invocar AplicarMarcaAguaSiCorresponde para cada plantilla.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_DeberiaInvocarAplicarMarcaAgua()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>Test</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with { EstadoVentaCodigo = "ACTIVA" };
        await casoDeUso.EjecutarAsync(request);

        _mockServicioMarcaAgua.Verify(
            s => s.AplicarMarcaAguaSiCorresponde(It.IsAny<string>(), "ACTIVA", "https://cdn.example.com/marca.png"),
            Times.Once);
    }

    /// <summary>
    /// Debería invocar ProcesarImagenesEnHtmlAsync para cada plantilla.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_DeberiaInvocarProcesarImagenes()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>Test</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        await casoDeUso.EjecutarAsync(CrearRequestBasico());

        _mockServicioImagenes.Verify(
            s => s.ProcesarImagenesEnHtmlAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Con múltiples plantillas, debería invocar el pipeline para cada una.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_MultiplesPlantillas_DeberiaInvocarPipelineParaCada()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>Pag 1</p>", "<p>Pag 2</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        await casoDeUso.EjecutarAsync(CrearRequestBasico());

        _mockServicioProcesamientoHtml.Verify(
            s => s.NormalizarHtml(It.IsAny<string>()), Times.Exactly(2));
        _mockServicioReemplazoVariables.Verify(
            s => s.ReemplazarVariables(It.IsAny<string>(), It.IsAny<CatalogoCompleto>(), It.IsAny<GenerarCertificadoRequest>()),
            Times.Exactly(2));
        _mockServicioImagenes.Verify(
            s => s.ProcesarImagenesEnHtmlAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    #endregion

    #region Variables del catálogo en respuesta

    /// <summary>
    /// La respuesta debería contener las variables del catálogo.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_DeberiaRetornarVariablesDelCatalogo()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>Test</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]", "[@prmPlan]"));

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsExitoso);
        Assert.Equal(2, resultado.Valor!.VariablesReemplazadas);
        Assert.Contains("[@prmNombresCompletos]", resultado.Valor.VariablesEncontradas);
        Assert.Contains("[@prmPlan]", resultado.Valor.VariablesEncontradas);
    }

    /// <summary>
    /// Solo las variables activas deberían contarse.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableInactiva_NoDeberiaContarseEnRespuesta()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>Test</p>");

        var catalogo = new CatalogoCompleto
        {
            Codigo = "CERTIFICADOS",
            Variables = new List<CatalogoVariable>
            {
                new() { CodigoVariable = "[@prmNombresCompletos]", EstaActiva = true, Orden = 1 },
                new() { CodigoVariable = "[@prmInactiva]", EstaActiva = false, Orden = 2 }
            }
        };
        ConfigurarCatalogo(catalogo);

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsExitoso);
        Assert.Equal(2, resultado.Valor!.VariablesEncontradas.Count);
    }

    #endregion

    #region HTML vacío

    /// <summary>
    /// Plantilla HTML vacía debería procesarse sin error.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_PlantillaHtmlVacia_DeberiaRetornarExito()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsExitoso);
    }

    #endregion
}
