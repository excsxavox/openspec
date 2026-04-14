using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Catalogos.Api.PruebasUnitarias.Helpers;
using SaludSa.Catalogos.Api.PuntosFinales.Catalogo.v1;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Servicios;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Catalogos.Api.PruebasUnitarias.PuntosFinales.Catalogo.v1;

/// <summary>
/// Pruebas unitarias para <see cref="CatalogoControlador"/>.
/// </summary>
public class CatalogoControladorPruebasUnitarias
{
    /// <summary>
    /// Rechaza agrupación de casos de uso nula.
    /// </summary>
    [Fact]
    public void Constructor_ConCasosDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var infra = new CatalogoServiciosInfraestructuraAgrupados(
            Mock.Of<IDeterminadorErrorServicio>(),
            Mock.Of<IProveedorIdTrace>(),
            Mock.Of<IProveedorParametrosQuery>());
        var logger = Mock.Of<ILoggerPort>();

        var ex = Assert.Throws<ArgumentNullException>(() => new CatalogoControlador(null!, infra, logger));
        Assert.Equal("casosDeUso", ex.ParamName);
    }

    /// <summary>
    /// Rechaza servicios de infraestructura nulos.
    /// </summary>
    [Fact]
    public void Constructor_ConServiciosInfraestructuraNull_DeberiaLanzarArgumentNullException()
    {
        var deps = new CatalogoControladorDependenciasPrueba();
        var casos = new CatalogoCasosDeUsoAgrupados(
            new CatalogoCasosDeUsoConsultas(
                deps.ObtenerCatalogoDinamico.Object,
                deps.ObtenerEmpresas.Object,
                deps.ObtenerGruposProducto.Object,
                deps.ObtenerProductos.Object,
                deps.ObtenerPlanes.Object,
                deps.ObtenerPlanesConPrecios.Object),
            new CatalogoCasosDeUsoRegistros(deps.RegistrarPersona.Object, deps.RegistrarPropiedad.Object));

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CatalogoControlador(casos, null!, Mock.Of<ILoggerPort>()));
        Assert.Equal("serviciosInfraestructura", ex.ParamName);
    }

    /// <summary>
    /// Rechaza logger de eventos nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var deps = new CatalogoControladorDependenciasPrueba();
        var casos = new CatalogoCasosDeUsoAgrupados(
            new CatalogoCasosDeUsoConsultas(
                deps.ObtenerCatalogoDinamico.Object,
                deps.ObtenerEmpresas.Object,
                deps.ObtenerGruposProducto.Object,
                deps.ObtenerProductos.Object,
                deps.ObtenerPlanes.Object,
                deps.ObtenerPlanesConPrecios.Object),
            new CatalogoCasosDeUsoRegistros(deps.RegistrarPersona.Object, deps.RegistrarPropiedad.Object));
        var infra = new CatalogoServiciosInfraestructuraAgrupados(
            deps.DeterminadorError.Object,
            deps.ProveedorIdTrace.Object,
            deps.ProveedorParametrosQuery.Object);

        var ex = Assert.Throws<ArgumentNullException>(() => new CatalogoControlador(casos, infra, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    /// <summary>
    /// Catálogo dinámico exitoso devuelve 200 con <see cref="RespuestaApi{T}"/>.
    /// </summary>
    [Fact]
    public async Task ObtenerCatalogo_ConResultadoExitoso_DeberiaRetornarOk()
    {
        var deps = new CatalogoControladorDependenciasPrueba();
        deps.ProveedorParametrosQuery
            .Setup(p => p.ObtenerParametros())
            .Returns(new Dictionary<string, string>());

        var datos = new { items = Array.Empty<object>() };
        deps.ObtenerCatalogoDinamico
            .Setup(c => c.EjecutarAsync(It.IsAny<ObtenerCatalogoDinamicoRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ObtenerCatalogoDinamicoResultado(true, datos, "ok", CodigoHttp: 200));

        var logger = new Mock<ILoggerPort>(MockBehavior.Loose);
        var controlador = deps.CrearControlador(logger.Object);

        var resultado = await controlador.ObtenerCatalogo("TIPO", null, true, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        var envoltorio = Assert.IsType<RespuestaApi<object>>(ok.Value);
        Assert.Same(datos, envoltorio.Data);
        Assert.Equal(200, envoltorio.Resultado.Codigo);
    }

    /// <summary>
    /// Fallo con código HTTP 400 se traduce a Bad Request.
    /// </summary>
    [Fact]
    public async Task ObtenerCatalogo_ConCodigo400_DeberiaRetornarBadRequest()
    {
        var deps = new CatalogoControladorDependenciasPrueba();
        deps.ProveedorParametrosQuery.Setup(p => p.ObtenerParametros()).Returns(new Dictionary<string, string>());
        deps.ObtenerCatalogoDinamico
            .Setup(c => c.EjecutarAsync(It.IsAny<ObtenerCatalogoDinamicoRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ObtenerCatalogoDinamicoResultado(
                false,
                null,
                "error validación",
                CodigoHttp: 400,
                Errores: ["detalle"]));

        var controlador = deps.CrearControlador(new Mock<ILoggerPort>(MockBehavior.Loose).Object);
        var resultado = await controlador.ObtenerCatalogo("X", null, true, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }
}
