using Moq;
using SaludSa.Compartido.Grpc.ConexionExterna;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Infraestructura.Servicios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerNombreArchivoDigitalizacionServicio"/>.
/// </summary>
public class ObtenerNombreArchivoDigitalizacionServicioPruebasUnitarias
{
    [Fact]
    public void Constructor_ConClienteNull_DeberiaLanzarArgumentNullException()
    {
        var mockLogger = new Mock<ILoggerPort>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerNombreArchivoDigitalizacionServicio(null!, mockLogger.Object));

        Assert.Equal("conexionExternaGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var mockCliente = new Mock<IConexionExternaGrpcClient>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerNombreArchivoDigitalizacionServicio(mockCliente.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerNombreArchivoAsync_CuandoClienteRetornaExitoYNombre_DeberiaRetornarNombreArchivo()
    {
        const string nombreEsperado = "archivo-digitalizacion.pdf";
        var mockCliente = new Mock<IConexionExternaGrpcClient>();
        var mockLogger = new Mock<ILoggerPort>();

        mockCliente
            .Setup(c => c.ObtenerNombreArchivoDigitalizacionAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ObtenerNombreArchivoDigitalizacionResponse { Exito = true, NombreArchivo = nombreEsperado });

        var servicio = new ObtenerNombreArchivoDigitalizacionServicio(mockCliente.Object, mockLogger.Object);

        var resultado = await servicio.ObtenerNombreArchivoAsync(123, CancellationToken.None);

        Assert.Equal(nombreEsperado, resultado);
    }

    [Fact]
    public async Task ObtenerNombreArchivoAsync_CuandoClienteRetornaExitoSinNombre_DeberiaRetornarNull()
    {
        var mockCliente = new Mock<IConexionExternaGrpcClient>();
        var mockLogger = new Mock<ILoggerPort>();

        mockCliente
            .Setup(c => c.ObtenerNombreArchivoDigitalizacionAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ObtenerNombreArchivoDigitalizacionResponse { Exito = true, NombreArchivo = "" });

        var servicio = new ObtenerNombreArchivoDigitalizacionServicio(mockCliente.Object, mockLogger.Object);

        var resultado = await servicio.ObtenerNombreArchivoAsync(456, CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerNombreArchivoAsync_CuandoClienteLanzaExcepcion_DeberiaRegistrarErrorYRetornarNull()
    {
        var mockCliente = new Mock<IConexionExternaGrpcClient>();
        var mockLogger = new Mock<ILoggerPort>();

        mockCliente
            .Setup(c => c.ObtenerNombreArchivoDigitalizacionAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error gRPC"));

        var servicio = new ObtenerNombreArchivoDigitalizacionServicio(mockCliente.Object, mockLogger.Object);

        var resultado = await servicio.ObtenerNombreArchivoAsync(789, CancellationToken.None);

        Assert.Null(resultado);
        mockLogger.Verify(
            l => l.Error(It.IsAny<string>(), It.IsAny<Exception>()),
            Times.Once);
    }
}
