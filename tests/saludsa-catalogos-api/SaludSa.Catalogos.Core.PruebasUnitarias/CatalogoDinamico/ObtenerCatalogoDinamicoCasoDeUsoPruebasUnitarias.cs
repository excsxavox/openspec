using Microsoft.Extensions.Options;
using Moq;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Catalogos.Core.PruebasUnitarias.CatalogoDinamico;

/// <summary>
/// Pruebas unitarias para ObtenerCatalogoDinamicoCasoDeUso.
/// </summary>
public class ObtenerCatalogoDinamicoCasoDeUsoPruebasUnitarias
{
    private static AffinityEndpointsOptions CrearOpcionesConEmpresas()
    {
        return new AffinityEndpointsOptions
        {
            Catalogos = new Dictionary<string, CatalogoConfig>
            {
                ["empresas"] = new CatalogoConfig
                {
                    Ruta = "/companies",
                    FiltrarSoloActivosEnRespuesta = true,
                    AgregarHierarchyCode = false
                }
            }
        };
    }

    [Fact]
    public void Constructor_DeberiaInstanciarseCorrectamente()
    {
        var mockCache = new Mock<IServicioCache>();
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockTransformador = new Mock<ITransformadorParametrosServicio>();
        var mockClaveCache = new Mock<IConstruccionClaveCacheServicio>();
        var options = Options.Create(CrearOpcionesConEmpresas());
        var mockLogger = new Mock<ILoggerPort>();

        var casoDeUso = new ObtenerCatalogoDinamicoCasoDeUso(
            mockCache.Object,
            mockAffinity.Object,
            mockTransformador.Object,
            mockClaveCache.Object,
            options,
            mockLogger.Object);

        Assert.NotNull(casoDeUso);
    }

    [Fact]
    public async Task EjecutarAsync_ConTipoCatalogoNoConfigurado_DeberiaRetornarError400()
    {
        var mockCache = new Mock<IServicioCache>();
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockTransformador = new Mock<ITransformadorParametrosServicio>();
        var mockClaveCache = new Mock<IConstruccionClaveCacheServicio>();
        var options = Options.Create(CrearOpcionesConEmpresas());
        var mockLogger = new Mock<ILoggerPort>();

        var casoDeUso = new ObtenerCatalogoDinamicoCasoDeUso(
            mockCache.Object,
            mockAffinity.Object,
            mockTransformador.Object,
            mockClaveCache.Object,
            options,
            mockLogger.Object);

        var request = new ObtenerCatalogoDinamicoRequest(
            TipoCatalogo: "catalogo_inexistente",
            Parametros: new Dictionary<string, string>());

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Equal(400, resultado.CodigoHttp);
        Assert.Equal("CATALOGO_NO_CONFIGURADO", resultado.CodigoError);
        Assert.Contains("no válido", resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConDatosEnCache_DeberiaRetornarExito()
    {
        var mockCache = new Mock<IServicioCache>();
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockTransformador = new Mock<ITransformadorParametrosServicio>();
        var mockClaveCache = new Mock<IConstruccionClaveCacheServicio>();
        var options = Options.Create(CrearOpcionesConEmpresas());
        var mockLogger = new Mock<ILoggerPort>();

        var jsonEmpresas = @"[{ ""id"": 1, ""name"": ""Empresa A"", ""status"": ""ACTIVO"", ""classification_id"": 4 }]";
        mockCache.Setup(c => c.ObtenerRawAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(jsonEmpresas);
        mockTransformador.Setup(t => t.Transformar(It.IsAny<Dictionary<string, string>>(), It.IsAny<CatalogoConfig>()))
            .Returns(new Dictionary<string, string>());
        mockClaveCache.Setup(k => k.Construir(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>()))
            .Returns("affinity:catalogos:empresas");

        var casoDeUso = new ObtenerCatalogoDinamicoCasoDeUso(
            mockCache.Object,
            mockAffinity.Object,
            mockTransformador.Object,
            mockClaveCache.Object,
            options,
            mockLogger.Object);

        var request = new ObtenerCatalogoDinamicoRequest(
            TipoCatalogo: "empresas",
            Parametros: new Dictionary<string, string>(),
            SoloActivos: true);

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.Exitoso);
        Assert.NotNull(resultado.Datos);
        Assert.Equal(200, resultado.CodigoHttp);
    }

    [Fact]
    public async Task EjecutarAsync_ConCacheVacioYAffinityFalla_DeberiaRetornarSinResultados404()
    {
        var mockCache = new Mock<IServicioCache>();
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockTransformador = new Mock<ITransformadorParametrosServicio>();
        var mockClaveCache = new Mock<IConstruccionClaveCacheServicio>();
        var options = Options.Create(CrearOpcionesConEmpresas());
        var mockLogger = new Mock<ILoggerPort>();

        mockCache.Setup(c => c.ObtenerRawAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
        mockAffinity.Setup(a => a.ObtenerCatalogoAsync(It.IsAny<string>(), It.IsAny<Dictionary<string, string>?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Affinity no disponible"));
        mockTransformador.Setup(t => t.Transformar(It.IsAny<Dictionary<string, string>>(), It.IsAny<CatalogoConfig>()))
            .Returns(new Dictionary<string, string>());
        mockClaveCache.Setup(k => k.Construir(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>()))
            .Returns("affinity:catalogos:empresas");

        var casoDeUso = new ObtenerCatalogoDinamicoCasoDeUso(
            mockCache.Object,
            mockAffinity.Object,
            mockTransformador.Object,
            mockClaveCache.Object,
            options,
            mockLogger.Object);

        var request = new ObtenerCatalogoDinamicoRequest(
            TipoCatalogo: "empresas",
            Parametros: new Dictionary<string, string>());

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Equal(404, resultado.CodigoHttp);
        Assert.Equal("SIN_RESULTADOS", resultado.CodigoError);
        mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("catálogo desde Affinity", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<InvalidOperationException>(),
                It.Is<Dictionary<string, string>>(d => d["TipoCatalogo"] == "empresas")),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConRedisArrayVacio_DeberiaRetornarSinResultados404()
    {
        var mockCache = new Mock<IServicioCache>();
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockTransformador = new Mock<ITransformadorParametrosServicio>();
        var mockClaveCache = new Mock<IConstruccionClaveCacheServicio>();
        var options = Options.Create(CrearOpcionesConEmpresas());
        var mockLogger = new Mock<ILoggerPort>();

        mockCache.Setup(c => c.ObtenerRawAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("[]");
        mockTransformador.Setup(t => t.Transformar(It.IsAny<Dictionary<string, string>>(), It.IsAny<CatalogoConfig>()))
            .Returns(new Dictionary<string, string>());
        mockClaveCache.Setup(k => k.Construir(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>()))
            .Returns("affinity:catalogos:empresas");

        var casoDeUso = new ObtenerCatalogoDinamicoCasoDeUso(
            mockCache.Object,
            mockAffinity.Object,
            mockTransformador.Object,
            mockClaveCache.Object,
            options,
            mockLogger.Object);

        var request = new ObtenerCatalogoDinamicoRequest(TipoCatalogo: "empresas", Parametros: new Dictionary<string, string>());
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Equal(404, resultado.CodigoHttp);
        Assert.Equal("SIN_RESULTADOS", resultado.CodigoError);
        mockLogger.Verify(l => l.Warning(It.Is<string>(s => s.Contains("array vacío")), It.IsAny<Dictionary<string, string>>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConClassificationIdYFiltroActivos_DeberiaAplicarFiltros()
    {
        var opts = new AffinityEndpointsOptions
        {
            Catalogos = new Dictionary<string, CatalogoConfig>
            {
                ["empresas"] = new CatalogoConfig
                {
                    Ruta = "/companies",
                    FiltrarSoloActivosEnRespuesta = true,
                    AgregarHierarchyCode = false
                }
            }
        };
        var mockCache = new Mock<IServicioCache>();
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockTransformador = new Mock<ITransformadorParametrosServicio>();
        var mockClaveCache = new Mock<IConstruccionClaveCacheServicio>();
        var mockLogger = new Mock<ILoggerPort>();

        var json = @"[
            { ""id"": 1, ""name"": ""A"", ""status"": ""ACTIVO"", ""classification_id"": 4 },
            { ""id"": 2, ""name"": ""B"", ""status"": ""INACTIVO"", ""classification_id"": 4 }
        ]";
        mockCache.Setup(c => c.ObtenerRawAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(json);
        mockTransformador.Setup(t => t.Transformar(It.IsAny<Dictionary<string, string>>(), It.IsAny<CatalogoConfig>())).Returns(new Dictionary<string, string>());
        mockClaveCache.Setup(k => k.Construir(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>())).Returns("affinity:catalogos:empresas");

        var casoDeUso = new ObtenerCatalogoDinamicoCasoDeUso(
            mockCache.Object, mockAffinity.Object, mockTransformador.Object, mockClaveCache.Object,
            Options.Create(opts), mockLogger.Object);

        var request = new ObtenerCatalogoDinamicoRequest(
            TipoCatalogo: "empresas",
            Parametros: new Dictionary<string, string>(),
            ClassificationId: 4,
            SoloActivos: true);

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.Exitoso);
        Assert.NotNull(resultado.Datos);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRetornarErrorInterno500()
    {
        var mockCache = new Mock<IServicioCache>();
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockTransformador = new Mock<ITransformadorParametrosServicio>();
        var mockClaveCache = new Mock<IConstruccionClaveCacheServicio>();
        var options = Options.Create(CrearOpcionesConEmpresas());
        var mockLogger = new Mock<ILoggerPort>();

        mockCache.Setup(c => c.ObtenerRawAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error inesperado"));
        mockTransformador.Setup(t => t.Transformar(It.IsAny<Dictionary<string, string>>(), It.IsAny<CatalogoConfig>()))
            .Returns(new Dictionary<string, string>());
        mockClaveCache.Setup(k => k.Construir(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>()))
            .Returns("affinity:catalogos:empresas");

        var casoDeUso = new ObtenerCatalogoDinamicoCasoDeUso(
            mockCache.Object,
            mockAffinity.Object,
            mockTransformador.Object,
            mockClaveCache.Object,
            options,
            mockLogger.Object);

        var request = new ObtenerCatalogoDinamicoRequest(TipoCatalogo: "empresas", Parametros: new Dictionary<string, string>());
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Equal(500, resultado.CodigoHttp);
        Assert.Equal("ERROR_INTERNO", resultado.CodigoError);
        mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("obtener catálogo", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<InvalidOperationException>(),
                It.Is<Dictionary<string, string>>(d => d["TipoCatalogo"] == "empresas")),
            Times.Once);
    }

    /// <summary>
    /// Con AgregarHierarchyCode = true se llama a FormatoTexto.AgregarCampoDerivadoCamelCase.
    /// Cubre rama ParsearJsonConHierarchyCode cuando config.AgregarHierarchyCode es true.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConAgregarHierarchyCode_DeberiaIncluirHierarchyCodeEnDatos()
    {
        var opts = new AffinityEndpointsOptions
        {
            Catalogos = new Dictionary<string, CatalogoConfig>
            {
                ["provincias"] = new CatalogoConfig
                {
                    Ruta = "/provinces",
                    FiltrarSoloActivosEnRespuesta = false,
                    AgregarHierarchyCode = true
                }
            }
        };
        var mockCache = new Mock<IServicioCache>();
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockTransformador = new Mock<ITransformadorParametrosServicio>();
        var mockClaveCache = new Mock<IConstruccionClaveCacheServicio>();
        var mockLogger = new Mock<ILoggerPort>();
        var json = @"[{""id"":1,""name"":""Pichincha"",""hierarchy_label"":""Ecuador/Pichincha""}]";
        mockCache.Setup(c => c.ObtenerRawAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(json);
        mockTransformador.Setup(t => t.Transformar(It.IsAny<Dictionary<string, string>>(), It.IsAny<CatalogoConfig>())).Returns(new Dictionary<string, string>());
        mockClaveCache.Setup(k => k.Construir(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>())).Returns("affinity:catalogos:provincias");

        var casoDeUso = new ObtenerCatalogoDinamicoCasoDeUso(
            mockCache.Object, mockAffinity.Object, mockTransformador.Object, mockClaveCache.Object,
            Options.Create(opts), mockLogger.Object);

        var request = new ObtenerCatalogoDinamicoRequest(TipoCatalogo: "provincias", Parametros: new Dictionary<string, string>());
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.Exitoso);
        Assert.NotNull(resultado.Datos);
    }
}
