using Grpc.Core;
using Moq;
using Reportes.Infraestructura.Servicios;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using System.Text.Json;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ResolverNombresCatalogoServicio"/>.
/// </summary>
public class ResolverNombresCatalogoServicioPruebasUnitarias
{
    [Fact]
    public void Constructor_ConClienteNull_DeberiaLanzarArgumentNullException()
    {
        var mockLogger = new Mock<ILoggerPort>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ResolverNombresCatalogoServicio(null!, mockLogger.Object));

        Assert.Equal("catalogosGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var mockCliente = new Mock<ICatalogosGrpcClient>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ResolverNombresCatalogoServicio(mockCliente.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ResolverNombresDesdeCatalogoAsync_ConCodigoVacio_DeberiaRetornarIdsSinLlamarGrpc()
    {
        var mockCliente = new Mock<ICatalogosGrpcClient>();
        var mockLogger = new Mock<ILoggerPort>();
        var servicio = new ResolverNombresCatalogoServicio(mockCliente.Object, mockLogger.Object);

        var resultado = await servicio.ResolverNombresDesdeCatalogoAsync("  ", "1,2", cancellationToken: CancellationToken.None);

        Assert.Equal("1,2", resultado);
        mockCliente.Verify(
            c => c.ObtenerCatalogoPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ResolverNombresDesdeCatalogoAsync_ConRespuestaExitosa_DeberiaSustituirPorValor()
    {
        var idDetalle = Guid.Parse("a1111111-1111-1111-1111-111111111111");
        var json = JsonSerializer.Serialize(new CatalogoCompletoDto
        {
            Detalles = new List<CatalogoDetalleDto>
            {
                new()
                {
                    IdCatalogoDetalles = idDetalle,
                    Codigo = "C1",
                    Valor = "Nombre legible",
                    Activo = true
                }
            }
        });

        var mockCliente = new Mock<ICatalogosGrpcClient>();
        mockCliente
            .Setup(c => c.ObtenerCatalogoPorCodigoAsync("CAT", It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(true, string.Empty, json, 1));

        var mockLogger = new Mock<ILoggerPort>();
        var servicio = new ResolverNombresCatalogoServicio(mockCliente.Object, mockLogger.Object);

        var resultado = await servicio.ResolverNombresDesdeCatalogoAsync(
            "CAT",
            idDetalle.ToString(),
            cancellationToken: CancellationToken.None);

        Assert.Equal("Nombre legible", resultado);
    }

    [Fact]
    public async Task ResolverNombresDesdeCatalogoAsync_ConJsonInvalido_DeberiaRetornarIdsYLRegistrarError()
    {
        var mockCliente = new Mock<ICatalogosGrpcClient>();
        mockCliente
            .Setup(c => c.ObtenerCatalogoPorCodigoAsync("CAT", It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(true, string.Empty, "{no-json", 0));

        var mockLogger = new Mock<ILoggerPort>();
        var servicio = new ResolverNombresCatalogoServicio(mockCliente.Object, mockLogger.Object);

        var resultado = await servicio.ResolverNombresDesdeCatalogoAsync("CAT", "1", cancellationToken: CancellationToken.None);

        Assert.Equal("1", resultado);
        mockLogger.Verify(
            l => l.Error("Error al deserializar datos de catálogo para resolución de nombres", It.IsAny<JsonException>()),
            Times.Once);
    }

    [Fact]
    public async Task ResolverNombresDesdeCatalogoAsync_ConRpcException_DeberiaRetornarIdsYLRegistrarError()
    {
        var mockCliente = new Mock<ICatalogosGrpcClient>();
        mockCliente
            .Setup(c => c.ObtenerCatalogoPorCodigoAsync("CAT", It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RpcException(new Status(StatusCode.Unavailable, "sin servicio")));

        var mockLogger = new Mock<ILoggerPort>();
        var servicio = new ResolverNombresCatalogoServicio(mockCliente.Object, mockLogger.Object);

        var resultado = await servicio.ResolverNombresDesdeCatalogoAsync("CAT", "x", cancellationToken: CancellationToken.None);

        Assert.Equal("x", resultado);
        mockLogger.Verify(
            l => l.Error("Error gRPC al obtener catálogo para resolución de nombres", It.IsAny<RpcException>()),
            Times.Once);
    }
}
