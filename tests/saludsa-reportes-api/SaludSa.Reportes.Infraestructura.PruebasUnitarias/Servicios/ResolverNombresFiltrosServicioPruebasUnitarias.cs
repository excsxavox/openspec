using Moq;
using Reportes.Aplicacion.Puertos;
using Reportes.Infraestructura.Servicios;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ResolverNombresFiltrosServicio"/>.
/// </summary>
public class ResolverNombresFiltrosServicioPruebasUnitarias
{
    private readonly Mock<IUsuariosGrpcClient> _mockUsuariosGrpcClient;
    private readonly Mock<ILoggerPort> _mockLoggerEventGrid;
    private readonly ResolverNombresFiltrosServicio _servicio;

    public ResolverNombresFiltrosServicioPruebasUnitarias()
    {
        _mockUsuariosGrpcClient = new Mock<IUsuariosGrpcClient>();
        _mockLoggerEventGrid = new Mock<ILoggerPort>();
        _servicio = new ResolverNombresFiltrosServicio(_mockUsuariosGrpcClient.Object, _mockLoggerEventGrid.Object);
    }

    [Fact]
    public void Constructor_ConUsuariosGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ResolverNombresFiltrosServicio(null!, mockLogger.Object));

        Assert.Equal("usuariosGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerEventGridNull_DeberiaLanzarArgumentNullException()
    {
        var mockUsuariosGrpcClient = new Mock<IUsuariosGrpcClient>();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ResolverNombresFiltrosServicio(mockUsuariosGrpcClient.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ResolverNombresZonificacionAsync_ConFiltrosNull_DeberiaRetornarDiccionarioVacio()
    {
        var resultado = await _servicio.ResolverNombresZonificacionAsync(null!, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockUsuariosGrpcClient.Verify(
            c => c.ObtenerNombreLugarPorIdAffinityAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _mockUsuariosGrpcClient.Verify(
            c => c.ObtenerNombreZonaPorIdAffinityAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ResolverNombresZonificacionAsync_ConFiltrosVacio_DeberiaRetornarDiccionarioVacio()
    {
        var filtros = new Dictionary<string, string>();
        var resultado = await _servicio.ResolverNombresZonificacionAsync(filtros, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ResolverNombresZonificacionAsync_ConClaveNoZonificacion_DeberiaRetornarIdSinResolver()
    {
        var filtros = new Dictionary<string, string>
        {
            { "otraClave", "123" }
        };

        var resultado = await _servicio.ResolverNombresZonificacionAsync(filtros, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal("123", resultado["otraClave"]);
        _mockUsuariosGrpcClient.Verify(
            c => c.ObtenerNombreLugarPorIdAffinityAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _mockUsuariosGrpcClient.Verify(
            c => c.ObtenerNombreZonaPorIdAffinityAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ResolverNombresZonificacionAsync_ConIdInvalido_DeberiaRetornarIdSinResolver()
    {
        var filtros = new Dictionary<string, string>
        {
            { "agencia", "abc" }
        };

        var resultado = await _servicio.ResolverNombresZonificacionAsync(filtros, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal("abc", resultado["agencia"]);
    }

    [Fact]
    public async Task ResolverNombresZonificacionAsync_ConIdValido_DeberiaResolverNombre()
    {
        var filtros = new Dictionary<string, string>
        {
            { "agencia", "123" }
        };

        _mockUsuariosGrpcClient
            .Setup(c => c.ObtenerNombreLugarPorIdAffinityAsync(123, It.IsAny<CancellationToken>()))
            .ReturnsAsync("Agencia Test");

        var resultado = await _servicio.ResolverNombresZonificacionAsync(filtros, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal("Agencia Test", resultado["agencia"]);
    }

    [Fact]
    public async Task ResolverNombresZonificacionAsync_ConIdNoEncontrado_DeberiaRetornarIdOriginal()
    {
        var filtros = new Dictionary<string, string>
        {
            { "region", "456" }
        };

        _mockUsuariosGrpcClient
            .Setup(c => c.ObtenerNombreZonaPorIdAffinityAsync(456, It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        var resultado = await _servicio.ResolverNombresZonificacionAsync(filtros, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal("456", resultado["region"]);
    }

    [Fact]
    public async Task ResolverNombresZonificacionAsync_ConValoresSeparadosPorComa_DeberiaResolverTodos()
    {
        var filtros = new Dictionary<string, string>
        {
            { "zona", "100, 200" }
        };

        _mockUsuariosGrpcClient
            .Setup(c => c.ObtenerNombreZonaPorIdAffinityAsync(100, It.IsAny<CancellationToken>()))
            .ReturnsAsync("Zona 1");
        _mockUsuariosGrpcClient
            .Setup(c => c.ObtenerNombreZonaPorIdAffinityAsync(200, It.IsAny<CancellationToken>()))
            .ReturnsAsync("Zona 2");

        var resultado = await _servicio.ResolverNombresZonificacionAsync(filtros, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal("Zona 1, Zona 2", resultado["zona"]);
    }

    [Fact]
    public async Task ResolverNombresZonificacionAsync_ConClaveAsesor_DeberiaRetornarIdSinResolver()
    {
        var filtros = new Dictionary<string, string>
        {
            { "asesor", "guid-asesor-id" }
        };

        var resultado = await _servicio.ResolverNombresZonificacionAsync(filtros, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal("guid-asesor-id", resultado["asesor"]);
        _mockUsuariosGrpcClient.Verify(
            c => c.ObtenerNombreLugarPorIdAffinityAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _mockUsuariosGrpcClient.Verify(
            c => c.ObtenerNombreZonaPorIdAffinityAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ResolverNombresZonificacionAsync_ConErrorGrpc_DeberiaRetornarIdOriginal()
    {
        var filtros = new Dictionary<string, string>
        {
            { "region", "144" }
        };

        _mockUsuariosGrpcClient
            .Setup(c => c.ObtenerNombreZonaPorIdAffinityAsync(144, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error gRPC"));

        var resultado = await _servicio.ResolverNombresZonificacionAsync(filtros, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal("144", resultado["region"]);
    }

    [Fact]
    public async Task ResolverNombresZonificacionAsync_ConMultiplesFiltrosIncluyendoAsesor_DeberiaResolverSoloLosValidos()
    {
        var filtros = new Dictionary<string, string>
        {
            { "region", "144" },
            { "zona", "193" },
            { "agencia", "657" },
            { "asesor", "guid-asesor-id" }
        };

        _mockUsuariosGrpcClient
            .Setup(c => c.ObtenerNombreZonaPorIdAffinityAsync(144, It.IsAny<CancellationToken>()))
            .ReturnsAsync("Región Costa");
        _mockUsuariosGrpcClient
            .Setup(c => c.ObtenerNombreZonaPorIdAffinityAsync(193, It.IsAny<CancellationToken>()))
            .ReturnsAsync("Norte Este");
        _mockUsuariosGrpcClient
            .Setup(c => c.ObtenerNombreLugarPorIdAffinityAsync(657, It.IsAny<CancellationToken>()))
            .ReturnsAsync("Agencia Ceibos");

        var resultado = await _servicio.ResolverNombresZonificacionAsync(filtros, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal(4, resultado.Count);
        Assert.Equal("Región Costa", resultado["region"]);
        Assert.Equal("Norte Este", resultado["zona"]);
        Assert.Equal("Agencia Ceibos", resultado["agencia"]);
        Assert.Equal("guid-asesor-id", resultado["asesor"]);
    }

    [Fact]
    public async Task ResolverNombresVendedoresAsync_ConErrorGrpc_DeberiaRetornarIdOriginal()
    {
        var idsAffinity = "2128";

        _mockUsuariosGrpcClient
            .Setup(c => c.ObtenerNombreUsuarioPorIdAffinityAsync(2128, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error gRPC"));

        var resultado = await _servicio.ResolverNombresVendedoresAsync(idsAffinity, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal("2128", resultado);
    }
}
