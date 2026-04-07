using Microsoft.Extensions.Options;
using Moq;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using System.Collections.Generic;

namespace SaludSa.Catalogos.Core.PruebasUnitarias.CatalogoGrpc;

/// <summary>
/// Pruebas unitarias para ObtenerCatalogoPorClaveGrpcCasoDeUso.
/// </summary>
public class ObtenerCatalogoPorClaveGrpcCasoDeUsoPruebasUnitarias
{
    private static AffinityEndpointsOptions OpcionesConEmpresas()
    {
        return new AffinityEndpointsOptions
        {
            Catalogos = new Dictionary<string, CatalogoConfig>
            {
                ["empresas"] = new CatalogoConfig { Ruta = "/companies" },
                ["planes"] = new CatalogoConfig { Ruta = "/planes" }
            }
        };
    }

    [Fact]
    public void Constructor_DeberiaInstanciarseCorrectamente()
    {
        var mockCache = new Mock<IServicioCache>();
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockClave = new Mock<IConstruccionClaveCacheServicio>();
        var options = Options.Create(OpcionesConEmpresas());
        var mockLogger = new Mock<ILoggerPort>();
        var casoDeUso = new ObtenerCatalogoPorClaveGrpcCasoDeUso(
            mockCache.Object, mockAffinity.Object, mockClave.Object, options, mockLogger.Object);
        Assert.NotNull(casoDeUso);
    }

    [Fact]
    public async Task EjecutarAsync_ConTipoCatalogoNoConfigurado_DeberiaRetornarError()
    {
        var mockCache = new Mock<IServicioCache>();
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockClave = new Mock<IConstruccionClaveCacheServicio>();
        var options = Options.Create(OpcionesConEmpresas());
        var mockLogger = new Mock<ILoggerPort>();
        var casoDeUso = new ObtenerCatalogoPorClaveGrpcCasoDeUso(
            mockCache.Object, mockAffinity.Object, mockClave.Object, options, mockLogger.Object);

        var request = new ObtenerCatalogoPorClaveGrpcRequest("tipo_inexistente", 1);
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.NotNull(resultado.Error);
        Assert.Contains("no válido", resultado.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConDatosEnCache_DeberiaRetornarExito()
    {
        var mockCache = new Mock<IServicioCache>();
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockClave = new Mock<IConstruccionClaveCacheServicio>();
        var options = Options.Create(OpcionesConEmpresas());
        var mockLogger = new Mock<ILoggerPort>();

        var json = @"[{""id"":1,""name"":""E1""}]";
        mockCache.Setup(c => c.ObtenerRawAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(json);
        mockClave.Setup(k => k.Construir(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>())).Returns("affinity:empresas:1");

        var casoDeUso = new ObtenerCatalogoPorClaveGrpcCasoDeUso(
            mockCache.Object, mockAffinity.Object, mockClave.Object, options, mockLogger.Object);
        var request = new ObtenerCatalogoPorClaveGrpcRequest("empresas", 1);
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.Exitoso);
        Assert.NotNull(resultado.DatosJson);
        Assert.Equal(1, resultado.TotalRegistros);
    }

    [Fact]
    public async Task EjecutarAsync_ConOpcionesVacias_DeberiaRetornarTipoNoValido()
    {
        var mockCache = new Mock<IServicioCache>();
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockClave = new Mock<IConstruccionClaveCacheServicio>();
        var options = Options.Create(new AffinityEndpointsOptions { Catalogos = new Dictionary<string, CatalogoConfig>() });
        var mockLogger = new Mock<ILoggerPort>();

        var casoDeUso = new ObtenerCatalogoPorClaveGrpcCasoDeUso(
            mockCache.Object, mockAffinity.Object, mockClave.Object, options, mockLogger.Object);
        var request = new ObtenerCatalogoPorClaveGrpcRequest("empresas", 1);
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Contains("no válido", resultado.Error!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRetornarError()
    {
        var mockCache = new Mock<IServicioCache>();
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockClave = new Mock<IConstruccionClaveCacheServicio>();
        var options = Options.Create(OpcionesConEmpresas());
        var mockLogger = new Mock<ILoggerPort>();

        mockCache.Setup(c => c.ObtenerRawAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de red"));
        mockClave.Setup(k => k.Construir(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>())).Returns("clave");

        var casoDeUso = new ObtenerCatalogoPorClaveGrpcCasoDeUso(
            mockCache.Object, mockAffinity.Object, mockClave.Object, options, mockLogger.Object);
        var request = new ObtenerCatalogoPorClaveGrpcRequest("empresas", 1);
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Contains("Error de red", resultado.Error);
        mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("catalogo gRPC", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<InvalidOperationException>(),
                It.Is<Dictionary<string, string>>(d => d["TipoCatalogo"] == "empresas")),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConAffinityLanza_DeberiaRegistrarErrorYRetornarNoEncontrado()
    {
        var mockCache = new Mock<IServicioCache>();
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockClave = new Mock<IConstruccionClaveCacheServicio>();
        var options = Options.Create(OpcionesConEmpresas());
        var mockLogger = new Mock<ILoggerPort>();

        mockCache.Setup(c => c.ObtenerRawAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
        mockClave.Setup(k => k.Construir("empresas", It.IsAny<Dictionary<string, string>>()))
            .Returns("affinity:grpc:empresas:1");
        mockAffinity.Setup(a => a.ObtenerCatalogoAsync("empresas", It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("timeout Affinity"));

        var casoDeUso = new ObtenerCatalogoPorClaveGrpcCasoDeUso(
            mockCache.Object, mockAffinity.Object, mockClave.Object, options, mockLogger.Object);
        var request = new ObtenerCatalogoPorClaveGrpcRequest("empresas", 1);
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.NotNull(resultado.Error);
        Assert.Contains("caché ni en Affinity", resultado.Error, StringComparison.Ordinal);
        mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("catálogo desde Affinity", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<InvalidOperationException>(),
                It.Is<Dictionary<string, string>>(d =>
                    d["TipoCatalogo"] == "empresas"
                    && d["Clave"] == "affinity:grpc:empresas:1"
                    && d["Parametros"].Contains("id=1", StringComparison.Ordinal))),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConAffinityLanzaParaPlanes_DeberiaRegistrarErrorConSponsorId()
    {
        var mockCache = new Mock<IServicioCache>();
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockClave = new Mock<IConstruccionClaveCacheServicio>();
        var options = Options.Create(OpcionesConEmpresas());
        var mockLogger = new Mock<ILoggerPort>();

        mockCache.Setup(c => c.ObtenerRawAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
        mockClave.Setup(k => k.Construir("planes", It.Is<Dictionary<string, string>>(d => d["sponsor_id"] == "9")))
            .Returns("affinity:grpc:planes:9");
        mockAffinity.Setup(a => a.ObtenerCatalogoAsync(
                "planes",
                It.Is<Dictionary<string, string>>(d => d["sponsor_id"] == "9"),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Affinity planes"));

        var casoDeUso = new ObtenerCatalogoPorClaveGrpcCasoDeUso(
            mockCache.Object, mockAffinity.Object, mockClave.Object, options, mockLogger.Object);
        var request = new ObtenerCatalogoPorClaveGrpcRequest("planes", 9);
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Contains("caché ni en Affinity", resultado.Error, StringComparison.Ordinal);
        mockAffinity.Verify(
            a => a.ObtenerCatalogoAsync(
                "planes",
                It.Is<Dictionary<string, string>>(d => d["sponsor_id"] == "9"),
                It.IsAny<CancellationToken>()),
            Times.Once);
        mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("catálogo desde Affinity", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<InvalidOperationException>(),
                It.Is<Dictionary<string, string>>(d =>
                    d["TipoCatalogo"] == "planes"
                    && d["Clave"] == "affinity:grpc:planes:9"
                    && d["Parametros"].Contains("sponsor_id=9", StringComparison.Ordinal))),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConParametroPlanes_DeberiaUsarSponsorId()
    {
        var mockCache = new Mock<IServicioCache>();
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockClave = new Mock<IConstruccionClaveCacheServicio>();
        var options = Options.Create(OpcionesConEmpresas());
        var mockLogger = new Mock<ILoggerPort>();

        mockCache.Setup(c => c.ObtenerRawAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync("[]");
        mockClave.Setup(k => k.Construir("planes", It.Is<Dictionary<string, string>>(d => d.ContainsKey("sponsor_id"))))
            .Returns("affinity:planes:9");

        var casoDeUso = new ObtenerCatalogoPorClaveGrpcCasoDeUso(
            mockCache.Object, mockAffinity.Object, mockClave.Object, options, mockLogger.Object);
        var request = new ObtenerCatalogoPorClaveGrpcRequest("planes", 9);
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        mockClave.Verify(k => k.Construir("planes", It.Is<Dictionary<string, string>>(d => d["sponsor_id"] == "9")), Times.Once);
    }
}
