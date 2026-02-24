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
    private static DependenciasGrpcClientes CrearDependenciasGrpcClientes()
    {
        var usuarios = new Mock<IUsuariosGrpcClient>().Object;
        var catalogos = new Mock<ICatalogosGrpcClient>().Object;
        return new DependenciasGrpcClientes(usuarios, catalogos);
    }

    [Fact]
    public void Constructor_ConDependenciasGrpcClientesNull_DeberiaLanzarArgumentNullException()
    {
        var logger = new Mock<ILoggerPort>().Object;

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConversionCodigosAffinityServicio(null!, logger));

        Assert.Equal("grpcClientes", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var grpcClientes = CrearDependenciasGrpcClientes();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConversionCodigosAffinityServicio(grpcClientes, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ConvertirCodigoProvinciaAIdAffinityAsync_ConCodigoNull_DeberiaRetornarNull()
    {
        var servicio = new ConversionCodigosAffinityServicio(CrearDependenciasGrpcClientes(), new Mock<ILoggerPort>().Object);

        var resultado = await servicio.ConvertirCodigoProvinciaAIdAffinityAsync(null!);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ConvertirCodigoProvinciaAIdAffinityAsync_ConCodigoVacio_DeberiaRetornarNull()
    {
        var servicio = new ConversionCodigosAffinityServicio(CrearDependenciasGrpcClientes(), new Mock<ILoggerPort>().Object);

        var resultado = await servicio.ConvertirCodigoProvinciaAIdAffinityAsync("   ");

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ConvertirCodigoGeneroAIdAffinityAsync_ConCodigoNull_DeberiaRetornarNull()
    {
        var servicio = new ConversionCodigosAffinityServicio(CrearDependenciasGrpcClientes(), new Mock<ILoggerPort>().Object);

        var resultado = await servicio.ConvertirCodigoGeneroAIdAffinityAsync(null!);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ConvertirCodigoTipoCuentaAIdAffinityAsync_ConCodigoNull_DeberiaRetornarNull()
    {
        var servicio = new ConversionCodigosAffinityServicio(CrearDependenciasGrpcClientes(), new Mock<ILoggerPort>().Object);

        var resultado = await servicio.ConvertirCodigoTipoCuentaAIdAffinityAsync(null);

        Assert.Null(resultado);
    }
}
