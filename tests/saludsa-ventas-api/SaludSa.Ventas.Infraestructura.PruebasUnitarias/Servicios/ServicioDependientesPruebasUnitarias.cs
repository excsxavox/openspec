using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.ConexionExterna;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioDependientes"/>.
/// </summary>
public class ServicioDependientesPruebasUnitarias
{
    private readonly Mock<IConexionExternaGrpcClient> _mockConexionExternaGrpcClient;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ServicioDependientesPruebasUnitarias()
    {
        _mockConexionExternaGrpcClient = new Mock<IConexionExternaGrpcClient>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    private static ServicioDependientes CrearServicio(
        IConexionExternaGrpcClient conexionExternaGrpcClient,
        ILoggerPort logger)
    {
        return new ServicioDependientes(conexionExternaGrpcClient, logger);
    }

    [Fact]
    public void Constructor_ConConexionExternaGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearServicio(null!, _mockLogger.Object));

        Assert.Equal("conexionExternaGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearServicio(_mockConexionExternaGrpcClient.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerDependientesAsync_ConNumeroCertificadoVacio_DeberiaRetornarListaVaciaYLoguearWarning()
    {
        var servicio = CrearServicio(
            _mockConexionExternaGrpcClient.Object,
            _mockLogger.Object);

        var resultado = await servicio.ObtenerDependientesAsync("   ");

        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(s => s.Contains("número de certificado vacío")),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("NumeroCertificado"))),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerDependientesAsync_ConRespuestaExitosa_DeberiaRetornarDependientes()
    {
        const string numeroCertificado = "CERT-123";
        var respuestaGrpc = new ObtenerDependientesResponse
        {
            Exito = true,
            Mensaje = "Dependientes obtenidos exitosamente"
        };
        respuestaGrpc.Dependientes.Add(new DependienteDto
        {
            DependentId = 1,
            Identification = "1234567890",
            IdentificationType = "Cédula",
            Names = "Juan",
            Surnames = "Pérez",
            Birthdate = "01-01-2000",
            Relationship = "Hijo",
            Gender = "M",
            Age = 10
        });

        _mockConexionExternaGrpcClient
            .Setup(c => c.ObtenerDependientesAsync(numeroCertificado, It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaGrpc);

        var servicio = CrearServicio(
            _mockConexionExternaGrpcClient.Object,
            _mockLogger.Object);

        var resultado = await servicio.ObtenerDependientesAsync(numeroCertificado);

        Assert.Single(resultado);
        Assert.Equal(1, resultado[0].Dependent_id);
        Assert.Equal("Juan", resultado[0].Names);
        Assert.Equal("1234567890", resultado[0].Identification);
        _mockConexionExternaGrpcClient.Verify(
            c => c.ObtenerDependientesAsync(numeroCertificado, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerDependientesAsync_ConListaVacia_DeberiaRetornarListaVacia()
    {
        const string numeroCertificado = "CERT-123";
        var respuestaGrpc = new ObtenerDependientesResponse
        {
            Exito = true,
            Mensaje = "Dependientes obtenidos exitosamente"
        };

        _mockConexionExternaGrpcClient
            .Setup(c => c.ObtenerDependientesAsync(numeroCertificado, It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaGrpc);

        var servicio = CrearServicio(
            _mockConexionExternaGrpcClient.Object,
            _mockLogger.Object);

        var resultado = await servicio.ObtenerDependientesAsync(numeroCertificado);

        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ObtenerDependientesAsync_ConRespuestaExitoFalse_DeberiaRetornarListaVaciaYLoguearWarning()
    {
        const string numeroCertificado = "CERT-123";
        var respuestaGrpc = new ObtenerDependientesResponse
        {
            Exito = false,
            Mensaje = "Error al obtener dependientes"
        };

        _mockConexionExternaGrpcClient
            .Setup(c => c.ObtenerDependientesAsync(numeroCertificado, It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaGrpc);

        var servicio = CrearServicio(
            _mockConexionExternaGrpcClient.Object,
            _mockLogger.Object);

        var resultado = await servicio.ObtenerDependientesAsync(numeroCertificado);

        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(s => s.Contains("Error al obtener dependientes desde gRPC")),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("NumeroCertificado"))),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerDependientesAsync_ConExcepcion_DeberiaRetornarListaVaciaYLoguearError()
    {
        const string numeroCertificado = "CERT-123";
        _mockConexionExternaGrpcClient
            .Setup(c => c.ObtenerDependientesAsync(numeroCertificado, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var servicio = CrearServicio(
            _mockConexionExternaGrpcClient.Object,
            _mockLogger.Object);

        var resultado = await servicio.ObtenerDependientesAsync(numeroCertificado);

        Assert.Empty(resultado);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error inesperado al consultar dependientes desde API de conexión externa vía gRPC")),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }
}
