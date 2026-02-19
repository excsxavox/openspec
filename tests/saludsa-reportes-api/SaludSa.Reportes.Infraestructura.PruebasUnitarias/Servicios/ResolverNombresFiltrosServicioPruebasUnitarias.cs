using Moq;
using Reportes.Aplicacion.Puertos;
using Reportes.Infraestructura.Servicios;
using SaludSa.Compartido.Grpc.Clientes;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ResolverNombresFiltrosServicio"/>.
/// </summary>
public class ResolverNombresFiltrosServicioPruebasUnitarias
{
    private readonly Mock<IUsuariosGrpcClient> _mockUsuariosGrpcClient;
    private readonly ResolverNombresFiltrosServicio _servicio;

    public ResolverNombresFiltrosServicioPruebasUnitarias()
    {
        _mockUsuariosGrpcClient = new Mock<IUsuariosGrpcClient>();
        _servicio = new ResolverNombresFiltrosServicio(_mockUsuariosGrpcClient.Object);
    }

    [Fact]
    public void Constructor_ConUsuariosGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ResolverNombresFiltrosServicio(null!));

        Assert.Equal("usuariosGrpcClient", ex.ParamName);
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
            .Setup(c => c.ObtenerNombreLugarPorIdAffinityAsync(456, It.IsAny<CancellationToken>()))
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
            .Setup(c => c.ObtenerNombreLugarPorIdAffinityAsync(100, It.IsAny<CancellationToken>()))
            .ReturnsAsync("Zona 1");
        _mockUsuariosGrpcClient
            .Setup(c => c.ObtenerNombreLugarPorIdAffinityAsync(200, It.IsAny<CancellationToken>()))
            .ReturnsAsync("Zona 2");

        var resultado = await _servicio.ResolverNombresZonificacionAsync(filtros, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal("Zona 1, Zona 2", resultado["zona"]);
    }
}
