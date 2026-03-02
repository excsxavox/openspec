using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.ConexionExterna;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using SaludSa.Ventas.Infraestructura.ManejadoresFichaCallCenter;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.ManejadoresFichaCallCenter;

/// <summary>
/// Pruebas unitarias para <see cref="ComplaintCallCenterManejador"/>.
/// </summary>
public class ComplaintCallCenterManejadorPruebasUnitarias
{
    [Fact]
    public void Constructor_ConGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ComplaintCallCenterManejador(null!));
        Assert.Equal("grpcClient", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerItemAsync_ConRespuestaExitosa_DeberiaRetornarItemConTipoComplaint()
    {
        var mockGrpc = new Mock<IConexionExternaGrpcClient>();
        mockGrpc
            .Setup(x => x.ObtenerComplaintCustomerSupportAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ObtenerComplaintCustomerSupportResponse { Exito = true, Mensaje = "OK", Contenido = "contenido" });

        var manejador = new ComplaintCallCenterManejador(mockGrpc.Object);
        var item = await manejador.ObtenerItemAsync("123");

        Assert.NotNull(item);
        Assert.Equal("complaint", item.Tipo);
        Assert.NotNull(item.Data);
        var datos = Assert.IsType<FichaClienteCallCenterDatosConContenido>(item.Data);
        Assert.True(datos.Exito);
        Assert.Equal("contenido", datos.Contenido);
    }

    [Fact]
    public async Task ObtenerItemAsync_CuandoGrpcLanzaExcepcion_DeberiaRetornarItemConDatosDeError()
    {
        var mockGrpc = new Mock<IConexionExternaGrpcClient>();
        mockGrpc
            .Setup(x => x.ObtenerComplaintCustomerSupportAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error gRPC"));

        var manejador = new ComplaintCallCenterManejador(mockGrpc.Object);
        var item = await manejador.ObtenerItemAsync("123");

        Assert.NotNull(item);
        Assert.Equal("complaint", item.Tipo);
        Assert.NotNull(item.Data);
        var datos = Assert.IsType<FichaClienteCallCenterDatosConContenido>(item.Data);
        Assert.False(datos.Exito);
        Assert.Equal("Error gRPC", datos.Mensaje);
        Assert.Equal(string.Empty, datos.Contenido);
    }
}
