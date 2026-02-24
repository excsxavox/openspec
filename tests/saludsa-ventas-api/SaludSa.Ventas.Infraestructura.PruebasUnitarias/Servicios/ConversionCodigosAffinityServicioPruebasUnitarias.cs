using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Infraestructura.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ConversionCodigosAffinityServicio"/>.
/// </summary>
public class ConversionCodigosAffinityServicioPruebasUnitarias
{
    [Fact]
    public void Constructor_ConGrpcClientesNull_DeberiaLanzarArgumentNullException()
    {
        var mockLogger = new Mock<ILoggerPort>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConversionCodigosAffinityServicio(null!, mockLogger.Object));

        Assert.Equal("grpcClientes", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var mockGrpc = new Mock<DependenciasGrpcClientes>(
            new Mock<IUsuariosGrpcClient>().Object,
            new Mock<ICatalogosGrpcClient>().Object);

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConversionCodigosAffinityServicio(mockGrpc.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ConvertirCodigoProvinciaAIdAffinityAsync_ConCodigoNull_DeberiaRetornarNull()
    {
        var mockGrpc = new Mock<DependenciasGrpcClientes>(
            new Mock<IUsuariosGrpcClient>().Object,
            new Mock<ICatalogosGrpcClient>().Object);
        var mockLogger = new Mock<ILoggerPort>();
        var servicio = new ConversionCodigosAffinityServicio(mockGrpc.Object, mockLogger.Object);

        var resultado = await servicio.ConvertirCodigoProvinciaAIdAffinityAsync(null!, CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ConvertirCodigoProvinciaAIdAffinityAsync_ConCodigoVacio_DeberiaRetornarNull()
    {
        var mockGrpc = new Mock<DependenciasGrpcClientes>(
            new Mock<IUsuariosGrpcClient>().Object,
            new Mock<ICatalogosGrpcClient>().Object);
        var mockLogger = new Mock<ILoggerPort>();
        var servicio = new ConversionCodigosAffinityServicio(mockGrpc.Object, mockLogger.Object);

        var resultado = await servicio.ConvertirCodigoProvinciaAIdAffinityAsync("", CancellationToken.None);

        Assert.Null(resultado);
    }
}
