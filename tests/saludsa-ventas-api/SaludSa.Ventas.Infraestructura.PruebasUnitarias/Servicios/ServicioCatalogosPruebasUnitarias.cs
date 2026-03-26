using Grpc.Core;
using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Infraestructura.Servicios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioCatalogos"/>.
/// </summary>
public class ServicioCatalogosPruebasUnitarias
{
    private readonly Mock<ICatalogosGrpcClient> _mockCatalogosGrpcClient;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ServicioCatalogosPruebasUnitarias()
    {
        _mockCatalogosGrpcClient = new Mock<ICatalogosGrpcClient>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ServicioCatalogos(_mockCatalogosGrpcClient.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarse()
    {
        var servicio = new ServicioCatalogos(_mockCatalogosGrpcClient.Object, _mockLogger.Object);
        Assert.NotNull(servicio);
    }

    [Fact]
    public async Task ObtenerValoresEstadoParaFiltroAsync_ConCodigosBuscadosNull_DeberiaRetornarListaVacia()
    {
        var servicio = new ServicioCatalogos(_mockCatalogosGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerValoresEstadoParaFiltroAsync("ESTADO", null!);
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockCatalogosGrpcClient.Verify(
            x => x.ObtenerCatalogoPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerValoresEstadoParaFiltroAsync_ConCodigosBuscadosVacios_DeberiaRetornarListaVacia()
    {
        var servicio = new ServicioCatalogos(_mockCatalogosGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerValoresEstadoParaFiltroAsync(
            "ESTADO",
            new List<string>());
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockCatalogosGrpcClient.Verify(
            x => x.ObtenerCatalogoPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerCatalogoCompletoAsync_CuandoRespuestaExitoYJsonValido_DeberiaRetornarCatalogoCompleto()
    {
        var datosJson = """{"catalogo":{"codigo":"ESTADO"},"detalles":[{"codigo":"VIGENTE","idCatalogoDetalles":"a1b2c3d4-0000-0000-0000-000000000001","valor":"Vigente","orden":1,"activo":true}]}""";
        _mockCatalogosGrpcClient
            .Setup(x => x.ObtenerCatalogoPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(true, "Ok", datosJson, 1));

        var servicio = new ServicioCatalogos(_mockCatalogosGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerCatalogoCompletoAsync("ESTADO");

        Assert.NotNull(resultado);
        Assert.Equal("ESTADO", resultado.Codigo);
        Assert.True(resultado.Variables.Count > 0);
        Assert.Equal("VIGENTE", resultado.Variables[0].CodigoVariable);
    }

    [Fact]
    public async Task ObtenerCatalogoCompletoAsync_CuandoRespuestaNoExitosa_DeberiaRetornarNull()
    {
        _mockCatalogosGrpcClient
            .Setup(x => x.ObtenerCatalogoPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(false, "Error", string.Empty, 0));

        var servicio = new ServicioCatalogos(_mockCatalogosGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerCatalogoCompletoAsync("ESTADO");

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerCatalogoCompletoAsync_CuandoLanzaJsonException_DeberiaRetornarNull()
    {
        _mockCatalogosGrpcClient
            .Setup(x => x.ObtenerCatalogoPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(true, "Ok", "{ invalid json ", 0));

        var servicio = new ServicioCatalogos(_mockCatalogosGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerCatalogoCompletoAsync("ESTADO");

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerCatalogoCompletoAsync_CuandoLanzaRpcException_DeberiaRetornarNull()
    {
        _mockCatalogosGrpcClient
            .Setup(x => x.ObtenerCatalogoPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RpcException(new Status(StatusCode.Unavailable, "gRPC no disponible")));

        var servicio = new ServicioCatalogos(_mockCatalogosGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerCatalogoCompletoAsync("ESTADO");

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerIdCatalogoDetallePorCodigoVariableAsync_ConCatalogoNull_DeberiaRetornarNull()
    {
        _mockCatalogosGrpcClient
            .Setup(x => x.ObtenerCatalogoPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(false, "Error", string.Empty, 0));

        var servicio = new ServicioCatalogos(_mockCatalogosGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerIdCatalogoDetallePorCodigoVariableAsync("ESTADO", "VIGENTE");

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerIdCatalogoDetallePorCodigoVariableAsync_ConCodigoVariableVacio_DeberiaRetornarNull()
    {
        var servicio = new ServicioCatalogos(_mockCatalogosGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerIdCatalogoDetallePorCodigoVariableAsync("ESTADO", "   ");

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerIdCatalogoDetallePorCodigoVariableAsync_ConVariableCoincidente_DeberiaRetornarId()
    {
        var idDetalle = Guid.NewGuid();
        var datosJson = $$"""{"catalogo":{"codigo":"ESTADO"},"detalles":[{"codigo":"VIGENTE","idCatalogoDetalles":"{{idDetalle}}","valor":"Vigente","orden":1,"activo":true}]}""";
        _mockCatalogosGrpcClient
            .Setup(x => x.ObtenerCatalogoPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(true, "Ok", datosJson, 1));

        var servicio = new ServicioCatalogos(_mockCatalogosGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerIdCatalogoDetallePorCodigoVariableAsync("ESTADO", "VIGENTE");

        Assert.NotNull(resultado);
        Assert.Equal(idDetalle.ToString(), resultado);
    }

    [Fact]
    public async Task ObtenerCodigoVariableParaFiltroAsync_ConCodigoBuscadoVacio_DeberiaRetornarNull()
    {
        var servicio = new ServicioCatalogos(_mockCatalogosGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerCodigoVariableParaFiltroAsync("ESTADO", "   ");

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerCodigoVariableParaFiltroAsync_ConCatalogoYVariableValidos_DeberiaRetornarCodigo()
    {
        var datosJson = """{"catalogo":{"codigo":"ESTADO"},"detalles":[{"codigo":"VIGENTE","idCatalogoDetalles":"a1b2c3d4-0000-0000-0000-000000000001","valor":"Vigente","orden":1,"activo":true}]}""";
        _mockCatalogosGrpcClient
            .Setup(x => x.ObtenerCatalogoPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(true, "Ok", datosJson, 1));

        var servicio = new ServicioCatalogos(_mockCatalogosGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerCodigoVariableParaFiltroAsync("ESTADO", "vigente");

        Assert.NotNull(resultado);
        Assert.Equal("VIGENTE", resultado);
    }

    [Fact]
    public async Task ObtenerValoresEstadoParaFiltroAsync_ConCodigosQueResuelvenEnCatalogo_DeberiaRetornarValores()
    {
        var datosJson = """{"catalogo":{"codigo":"ESTADO"},"detalles":[{"codigo":"VIGENTE","idCatalogoDetalles":"a1b2c3d4-0000-0000-0000-000000000001","valor":"Vigente","orden":1,"activo":true}]}""";
        _mockCatalogosGrpcClient
            .Setup(x => x.ObtenerCatalogoPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(true, "Ok", datosJson, 1));

        var servicio = new ServicioCatalogos(_mockCatalogosGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerValoresEstadoParaFiltroAsync("ESTADO", new[] { "VIGENTE" });

        Assert.NotNull(resultado);
        Assert.True(resultado.Count > 0);
    }
}
