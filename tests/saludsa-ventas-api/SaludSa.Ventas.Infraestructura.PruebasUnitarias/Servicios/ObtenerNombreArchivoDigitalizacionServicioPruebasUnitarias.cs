using Moq;
using SaludSa.Compartido.Grpc.ConexionExterna;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Infraestructura.Servicios;
using Xunit;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerNombreArchivoDigitalizacionServicio"/>.
/// </summary>
public class ObtenerNombreArchivoDigitalizacionServicioPruebasUnitarias
{
    [Fact]
    public void Constructor_ConConexionExternaGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var logger = new Mock<ILoggerPort>().Object;

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerNombreArchivoDigitalizacionServicio(null!, logger));

        Assert.Equal("conexionExternaGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var cliente = new Mock<IConexionExternaGrpcClient>().Object;

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerNombreArchivoDigitalizacionServicio(cliente, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerNombreArchivoAsync_CuandoRespuestaExitoYNombreArchivo_DeberiaRetornarNombre()
    {
        const string nombreEsperado = "documento-123.pdf";
        var mockCliente = new Mock<IConexionExternaGrpcClient>();
        mockCliente
            .Setup(c => c.ObtenerNombreArchivoDigitalizacionAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ObtenerNombreArchivoDigitalizacionResponse
            {
                Exito = true,
                NombreArchivo = nombreEsperado
            });

        var servicio = new ObtenerNombreArchivoDigitalizacionServicio(
            mockCliente.Object,
            new Mock<ILoggerPort>().Object);

        var resultado = await servicio.ObtenerNombreArchivoAsync(contractId: 1, CancellationToken.None);

        Assert.Equal(nombreEsperado, resultado);
    }

    [Fact]
    public async Task ObtenerNombreArchivoAsync_CuandoRespuestaNoExito_DeberiaRetornarNull()
    {
        var mockCliente = new Mock<IConexionExternaGrpcClient>();
        mockCliente
            .Setup(c => c.ObtenerNombreArchivoDigitalizacionAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ObtenerNombreArchivoDigitalizacionResponse
            {
                Exito = false,
                NombreArchivo = string.Empty
            });

        var servicio = new ObtenerNombreArchivoDigitalizacionServicio(
            mockCliente.Object,
            new Mock<ILoggerPort>().Object);

        var resultado = await servicio.ObtenerNombreArchivoAsync(contractId: 1, CancellationToken.None);

        Assert.Null(resultado);
    }
}
