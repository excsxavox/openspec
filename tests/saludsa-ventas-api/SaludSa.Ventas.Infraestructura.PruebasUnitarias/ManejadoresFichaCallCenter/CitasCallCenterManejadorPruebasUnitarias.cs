using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.ConexionExterna;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using SaludSa.Ventas.Infraestructura.ManejadoresFichaCallCenter;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.ManejadoresFichaCallCenter;

/// <summary>
/// Pruebas unitarias para <see cref="CitasCallCenterManejador"/>.
/// </summary>
public class CitasCallCenterManejadorPruebasUnitarias
{
    [Fact]
    public void Constructor_ConGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CitasCallCenterManejador(null!));
        Assert.Equal("grpcClient", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerItemAsync_ConRespuestaExitosa_DeberiaRetornarItemConTipoCitas()
    {
        var mockGrpc = new Mock<IConexionExternaGrpcClient>();
        mockGrpc
            .Setup(x => x.ObtenerCitasCustomerSupportAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ObtenerCitasCustomerSupportResponse { Exito = true, Mensaje = "OK" });

        var manejador = new CitasCallCenterManejador(mockGrpc.Object);
        var item = await manejador.ObtenerItemAsync("123");

        Assert.NotNull(item);
        Assert.Equal("citas", item.Tipo);
        Assert.NotNull(item.Data);
        var datos = Assert.IsType<FichaClienteCallCenterDatosConLista>(item.Data);
        Assert.True(datos.Exito);
        Assert.Equal("OK", datos.Mensaje);
    }

    [Fact]
    public async Task ObtenerItemAsync_CuandoGrpcLanzaExcepcion_DeberiaRetornarItemConDatosDeError()
    {
        var mockGrpc = new Mock<IConexionExternaGrpcClient>();
        mockGrpc
            .Setup(x => x.ObtenerCitasCustomerSupportAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error gRPC"));

        var manejador = new CitasCallCenterManejador(mockGrpc.Object);
        var item = await manejador.ObtenerItemAsync("123");

        Assert.NotNull(item);
        Assert.Equal("citas", item.Tipo);
        Assert.NotNull(item.Data);
        var datos = Assert.IsType<FichaClienteCallCenterDatosConLista>(item.Data);
        Assert.False(datos.Exito);
        Assert.Equal("Error gRPC", datos.Mensaje);
    }
}
