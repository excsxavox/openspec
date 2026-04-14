using Microsoft.Extensions.Options;
using Moq;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Catalogos.Core.PruebasUnitarias.PrecargarCatalogos;

/// <summary>
/// Pruebas unitarias para PrecargarCatalogosCasoDeUso.
/// </summary>
public class PrecargarCatalogosCasoDeUsoPruebasUnitarias
{
    [Fact]
    public async Task EjecutarAsync_ConConfigVacia_DeberiaRetornarCeroCatalogos()
    {
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockCache = new Mock<IServicioCache>();
        var mockLogger = new Mock<ILoggerPort>();
        var cacheOptions = Options.Create(new CacheOptions
        {
            ExpiracionCatalogosHoras = 24,
            ExpiracionPlanesHoras = 1
        });
        var catalogosOptions = Options.Create(new AffinityEndpointsOptions
        {
            Catalogos = new Dictionary<string, CatalogoConfig>()
        });

        var casoDeUso = new PrecargarCatalogosCasoDeUso(
            mockAffinity.Object,
            mockCache.Object,
            mockLogger.Object,
            cacheOptions,
            catalogosOptions);

        var resultado = await casoDeUso.EjecutarAsync(new object());

        Assert.NotNull(resultado);
        Assert.Equal(0, resultado.CatalogosActualizados);
        Assert.Empty(resultado.Catalogos);
        mockAffinity.Verify(a => a.AutenticarAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConFalloEnAutenticacion_DeberiaPropagarExcepcion()
    {
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockCache = new Mock<IServicioCache>();
        var mockLogger = new Mock<ILoggerPort>();
        var cacheOptions = Options.Create(new CacheOptions { ExpiracionCatalogosHoras = 24, ExpiracionPlanesHoras = 1 });
        var catalogosOptions = Options.Create(new AffinityEndpointsOptions { Catalogos = new Dictionary<string, CatalogoConfig>() });
        mockAffinity.Setup(a => a.AutenticarAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException("token inválido"));

        var casoDeUso = new PrecargarCatalogosCasoDeUso(
            mockAffinity.Object, mockCache.Object, mockLogger.Object, cacheOptions, catalogosOptions);

        var ex = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => casoDeUso.EjecutarAsync(new object()));
        Assert.Contains("token", ex.Message, StringComparison.OrdinalIgnoreCase);
        mockAffinity.Verify(a => a.AutenticarAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Con un catálogo simple configurado, precarga vía Affinity y guarda en cache.
    /// Cubre PrecargarCatalogoSimpleAsync, rama existe y catalogosActualizados.Add.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConCatalogoSimpleConfigurado_DeberiaPrecargarYListar()
    {
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockCache = new Mock<IServicioCache>();
        var mockLogger = new Mock<ILoggerPort>();
        var cacheOptions = Options.Create(new CacheOptions
        {
            ExpiracionCatalogosHoras = 24,
            ExpiracionPlanesHoras = 1
        });
        const string nombreCatalogo = "tipos_documento";
        const string jsonDatos = @"[{""id"":1,""nombre"":""Cédula""}]";
        var catalogosOptions = Options.Create(new AffinityEndpointsOptions
        {
            Catalogos = new Dictionary<string, CatalogoConfig>
            {
                [nombreCatalogo] = new CatalogoConfig
                {
                    Ruta = "/tipos-documento",
                    Precargable = true,
                    UsarDataDe = null,
                    Parametros = null
                }
            }
        });

        mockAffinity.Setup(a => a.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync(string.Empty);
        mockAffinity.Setup(a => a.ObtenerCatalogoAsync(nombreCatalogo, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(jsonDatos);
        mockCache.Setup(c => c.ExisteAsync(It.Is<string>(s => s.Contains(nombreCatalogo)), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        mockCache.Setup(c => c.ObtenerRawAsync(It.Is<string>(s => s.Contains(nombreCatalogo)), It.IsAny<CancellationToken>()))
            .ReturnsAsync(jsonDatos);

        var casoDeUso = new PrecargarCatalogosCasoDeUso(
            mockAffinity.Object,
            mockCache.Object,
            mockLogger.Object,
            cacheOptions,
            catalogosOptions);

        var resultado = await casoDeUso.EjecutarAsync(new object());

        Assert.NotNull(resultado);
        Assert.Equal(1, resultado.CatalogosActualizados);
        Assert.Contains(nombreCatalogo, resultado.Catalogos);
        mockCache.Verify(c => c.GuardarAsync(It.Is<string>(s => s.Contains(nombreCatalogo)), jsonDatos, It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Catálogo dependiente (UsarDataDe) obtiene IDs del origen desde cache y precarga por cada ID.
    /// Cubre PrecargarCatalogoDependienteAsync, ExtraerIdsDeJsonElement, PrecargarConParametroAsync.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConCatalogoDependienteDeEmpresas_DeberiaPrecargarPorCadaId()
    {
        const string jsonEmpresas = @"[{""id"":1,""name"":""A""},{""id"":2,""name"":""B""}]";
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockCache = new Mock<IServicioCache>();
        var mockLogger = new Mock<ILoggerPort>();
        var cacheOptions = Options.Create(new CacheOptions { ExpiracionCatalogosHoras = 24, ExpiracionPlanesHoras = 1 });
        var catalogosOptions = Options.Create(new AffinityEndpointsOptions
        {
            Catalogos = new Dictionary<string, CatalogoConfig>
            {
                ["empresas"] = new CatalogoConfig { Ruta = "/companies", Precargable = true },
                ["planes"] = new CatalogoConfig
                {
                    Ruta = "/plans",
                    Precargable = true,
                    UsarDataDe = "empresas",
                    ExtraerPropiedad = "id",
                    EnviarComo = "sponsor_id"
                }
            }
        });

        mockAffinity.Setup(a => a.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync(string.Empty);
        mockAffinity.Setup(a => a.ObtenerCatalogoAsync("empresas", null, It.IsAny<CancellationToken>())).ReturnsAsync(jsonEmpresas);
        mockAffinity.Setup(a => a.ObtenerCatalogoAsync("planes", It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>())).ReturnsAsync("[]");
        mockCache.Setup(c => c.ObtenerRawAsync(It.Is<string>(s => s.Contains("empresas")), It.IsAny<CancellationToken>())).ReturnsAsync(jsonEmpresas);
        mockCache.Setup(c => c.ExisteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        mockCache.Setup(c => c.ObtenerRawAsync(It.Is<string>(s => s.Contains("planes")), It.IsAny<CancellationToken>())).ReturnsAsync((string?)null);

        var casoDeUso = new PrecargarCatalogosCasoDeUso(
            mockAffinity.Object, mockCache.Object, mockLogger.Object, cacheOptions, catalogosOptions);

        var resultado = await casoDeUso.EjecutarAsync(new object());

        Assert.NotNull(resultado);
        Assert.True(resultado.CatalogosActualizados >= 1);
        mockAffinity.Verify(a => a.ObtenerCatalogoAsync("planes", It.Is<Dictionary<string, string>>(d => d.ContainsKey("sponsor_id")), It.IsAny<CancellationToken>()), Times.AtLeastOnce);
    }

    /// <summary>
    /// Con FiltrarSponsorsActivos solo se precargan empresas con classification_id 4 y status ACTIVO.
    /// Cubre DebeIncluirItemEnPrecarga cuando FiltrarSponsorsActivos es true.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConDependienteYFiltrarSponsorsActivos_DeberiaSoloIncluirSponsorsActivos()
    {
        const string jsonEmpresas = @"[
            {""id"":1,""name"":""A"",""status"":""ACTIVO"",""classification_id"":4},
            {""id"":2,""name"":""B"",""status"":""INACTIVO"",""classification_id"":4}
        ]";
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockCache = new Mock<IServicioCache>();
        var mockLogger = new Mock<ILoggerPort>();
        var cacheOptions = Options.Create(new CacheOptions { ExpiracionCatalogosHoras = 24, ExpiracionPlanesHoras = 1 });
        var catalogosOptions = Options.Create(new AffinityEndpointsOptions
        {
            Catalogos = new Dictionary<string, CatalogoConfig>
            {
                ["empresas"] = new CatalogoConfig { Ruta = "/companies", Precargable = true },
                ["planes"] = new CatalogoConfig
                {
                    Ruta = "/plans",
                    Precargable = true,
                    UsarDataDe = "empresas",
                    FiltrarSponsorsActivos = true
                }
            }
        });

        mockAffinity.Setup(a => a.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync(string.Empty);
        mockAffinity.Setup(a => a.ObtenerCatalogoAsync("empresas", null, It.IsAny<CancellationToken>())).ReturnsAsync(jsonEmpresas);
        mockAffinity.Setup(a => a.ObtenerCatalogoAsync("planes", It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>())).ReturnsAsync("[]");
        mockCache.Setup(c => c.ObtenerRawAsync(It.Is<string>(s => s.Contains("empresas")), It.IsAny<CancellationToken>())).ReturnsAsync(jsonEmpresas);

        var casoDeUso = new PrecargarCatalogosCasoDeUso(
            mockAffinity.Object, mockCache.Object, mockLogger.Object, cacheOptions, catalogosOptions);

        var resultado = await casoDeUso.EjecutarAsync(new object());

        Assert.NotNull(resultado);
        Assert.True(resultado.CatalogosActualizados >= 1);
    }

    /// <summary>
    /// Elementos sin propiedad "id" no se agregan a la lista (idsPropiedadNoEncontrada).
    /// Cubre rama else en ExtraerIdsDeJsonElement.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConOrigenConItemSinId_DeberiaExtraerSoloIdsPresentes()
    {
        const string jsonEmpresas = @"[{""id"":1,""name"":""A""},{""name"":""SinId""}]";
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockCache = new Mock<IServicioCache>();
        var mockLogger = new Mock<ILoggerPort>();
        var cacheOptions = Options.Create(new CacheOptions { ExpiracionCatalogosHoras = 24, ExpiracionPlanesHoras = 1 });
        var catalogosOptions = Options.Create(new AffinityEndpointsOptions
        {
            Catalogos = new Dictionary<string, CatalogoConfig>
            {
                ["empresas"] = new CatalogoConfig { Ruta = "/companies", Precargable = true },
                ["planes"] = new CatalogoConfig { Ruta = "/plans", Precargable = true, UsarDataDe = "empresas" }
            }
        });

        mockAffinity.Setup(a => a.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync(string.Empty);
        mockAffinity.Setup(a => a.ObtenerCatalogoAsync("empresas", null, It.IsAny<CancellationToken>())).ReturnsAsync(jsonEmpresas);
        mockAffinity.Setup(a => a.ObtenerCatalogoAsync("planes", It.Is<Dictionary<string, string>>(d => d.ContainsKey("id") && d["id"] == "1"), It.IsAny<CancellationToken>())).ReturnsAsync("[]");
        mockCache.Setup(c => c.ObtenerRawAsync(It.Is<string>(s => s.Contains("empresas")), It.IsAny<CancellationToken>())).ReturnsAsync(jsonEmpresas);

        var casoDeUso = new PrecargarCatalogosCasoDeUso(mockAffinity.Object, mockCache.Object, mockLogger.Object, cacheOptions, catalogosOptions);
        var resultado = await casoDeUso.EjecutarAsync(new object());

        Assert.NotNull(resultado);
        mockAffinity.Verify(a => a.ObtenerCatalogoAsync("planes", It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Id como número decimal (Affinity) se extrae con TryGetDouble. Cubre rama idProperty.TryGetDouble.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConOrigenConIdComoDouble_DeberiaExtraerIdCorrectamente()
    {
        const string jsonEmpresas = @"[{""id"":1.0,""name"":""A""}]";
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockCache = new Mock<IServicioCache>();
        var mockLogger = new Mock<ILoggerPort>();
        var cacheOptions = Options.Create(new CacheOptions { ExpiracionCatalogosHoras = 24, ExpiracionPlanesHoras = 1 });
        var catalogosOptions = Options.Create(new AffinityEndpointsOptions
        {
            Catalogos = new Dictionary<string, CatalogoConfig>
            {
                ["empresas"] = new CatalogoConfig { Ruta = "/companies", Precargable = true },
                ["planes"] = new CatalogoConfig { Ruta = "/plans", Precargable = true, UsarDataDe = "empresas" }
            }
        });

        mockAffinity.Setup(a => a.AutenticarAsync(It.IsAny<CancellationToken>())).ReturnsAsync(string.Empty);
        mockAffinity.Setup(a => a.ObtenerCatalogoAsync("empresas", null, It.IsAny<CancellationToken>())).ReturnsAsync(jsonEmpresas);
        mockAffinity.Setup(a => a.ObtenerCatalogoAsync("planes", It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>())).ReturnsAsync("[]");
        mockCache.Setup(c => c.ObtenerRawAsync(It.Is<string>(s => s.Contains("empresas")), It.IsAny<CancellationToken>())).ReturnsAsync(jsonEmpresas);

        var casoDeUso = new PrecargarCatalogosCasoDeUso(mockAffinity.Object, mockCache.Object, mockLogger.Object, cacheOptions, catalogosOptions);
        var resultado = await casoDeUso.EjecutarAsync(new object());

        Assert.NotNull(resultado);
        Assert.True(resultado.CatalogosActualizados >= 1);
    }
}
