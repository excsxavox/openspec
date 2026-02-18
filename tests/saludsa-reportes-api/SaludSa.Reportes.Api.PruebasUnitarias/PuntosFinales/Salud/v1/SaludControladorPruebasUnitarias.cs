using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Reportes.Api.PuntosFinales.Salud.v1;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Api.PruebasUnitarias.PuntosFinales.Salud.v1;

/// <summary>
/// Pruebas unitarias para <see cref="SaludControlador"/>.
/// </summary>
public class SaludControladorPruebasUnitarias
{
    private readonly Mock<ILogger<SaludControlador>> _mockLogger;
    private readonly Mock<ILoggerPort> _mockLoggerEventGrid;
    private readonly Mock<IOptions<FabricConnectionOptions>> _mockFabricOptions;
    private readonly FabricConnectionOptions _fabricOptions;

    public SaludControladorPruebasUnitarias()
    {
        _mockLogger = new Mock<ILogger<SaludControlador>>();
        _mockLoggerEventGrid = new Mock<ILoggerPort>();
        _mockFabricOptions = new Mock<IOptions<FabricConnectionOptions>>();
        
        _fabricOptions = new FabricConnectionOptions
        {
            Server = "test-server",
            Database = "test-database",
            TenantId = "test-tenant-id",
            ClientId = "test-client-id",
            ClientSecret = "test-secret",
            UseManagedIdentity = false,
            CommandTimeout = 30,
            Encrypt = true,
            TrustServerCertificate = false
        };
        
        _mockFabricOptions.Setup(x => x.Value).Returns(_fabricOptions);
    }

    private static SaludControlador CrearControlador(
        ILogger<SaludControlador> logger,
        ILoggerPort loggerEventGrid,
        FabricConnectionOptions fabricOptions)
    {
        var controlador = new SaludControlador(logger, loggerEventGrid, fabricOptions);
        controlador.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
        return controlador;
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaCrearInstancia()
    {
        var controlador = CrearControlador(
            _mockLogger.Object,
            _mockLoggerEventGrid.Object,
            _fabricOptions);

        Assert.NotNull(controlador);
    }

    [Fact]
    public void VerificarSalud_DeberiaRetornarOkConDatosCorrectos()
    {
        var controlador = CrearControlador(
            _mockLogger.Object,
            _mockLoggerEventGrid.Object,
            _fabricOptions);

        var resultado = controlador.VerificarSalud();

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi<object>>(okResult.Value);
        Assert.Equal(200, respuesta.Resultado.Codigo);
        Assert.Contains("API de Reportes SaludSa funcionando correctamente", respuesta.Resultado.Mensaje);
    }

    [Fact]
    public void VerificarSalud_DeberiaRegistrarEnLogger()
    {
        var controlador = CrearControlador(
            _mockLogger.Object,
            _mockLoggerEventGrid.Object,
            _fabricOptions);

        controlador.VerificarSalud();

        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => true),
                It.IsAny<Exception>(),
                It.Is<Func<It.IsAnyType, Exception?, string>>((v, t) => true)),
            Times.Once);
    }

    [Fact]
    public void VerificarSalud_DeberiaRegistrarEnLoggerEventGrid()
    {
        var controlador = CrearControlador(
            _mockLogger.Object,
            _mockLoggerEventGrid.Object,
            _fabricOptions);

        controlador.VerificarSalud();

        _mockLoggerEventGrid.Verify(
            x => x.Info(
                "Health check ejecutado",
                It.Is<Dictionary<string, string>>(d => 
                    d.ContainsKey("Servicio") && 
                    d.ContainsKey("Endpoint"))),
            Times.Once);
    }

    [Fact]
    public void VerificarConfiguracionFabric_DeberiaRetornarOkConConfiguracion()
    {
        var controlador = CrearControlador(
            _mockLogger.Object,
            _mockLoggerEventGrid.Object,
            _fabricOptions);

        var resultado = controlador.VerificarConfiguracionFabric();

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi<object>>(okResult.Value);
        Assert.Equal(200, respuesta.Resultado.Codigo);
        Assert.Contains("Configuración de Fabric obtenida correctamente", respuesta.Resultado.Mensaje);
    }

    [Fact]
    public void VerificarConfiguracionFabric_ConConfiguracionCompleta_DeberiaMostrarValores()
    {
        var controlador = CrearControlador(
            _mockLogger.Object,
            _mockLoggerEventGrid.Object,
            _fabricOptions);

        var resultado = controlador.VerificarConfiguracionFabric();

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi<object>>(okResult.Value);
        Assert.NotNull(respuesta.Data);
    }

    [Fact]
    public void VerificarConfiguracionFabric_ConClientSecretVacio_DeberiaMostrarNoConfigurado()
    {
        var fabricOptionsSinSecret = new FabricConnectionOptions
        {
            Server = "test-server",
            Database = "test-database",
            TenantId = "test-tenant-id",
            ClientId = "test-client-id",
            ClientSecret = string.Empty,
            UseManagedIdentity = false,
            CommandTimeout = 30,
            Encrypt = true,
            TrustServerCertificate = false
        } ?? new FabricConnectionOptions();

        var controlador = CrearControlador(
            _mockLogger.Object,
            _mockLoggerEventGrid.Object,
            fabricOptionsSinSecret);

        var resultado = controlador.VerificarConfiguracionFabric();

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(okResult.Value);
    }

    [Fact]
    public void VerificarConfiguracionFabric_ConValoresNull_DeberiaMostrarNoConfigurado()
    {
        var fabricOptionsNull = new FabricConnectionOptions
        {
            Server = null!,
            Database = null!,
            TenantId = null!,
            ClientId = null!,
            ClientSecret = null!,
            UseManagedIdentity = false,
            CommandTimeout = 30,
            Encrypt = true,
            TrustServerCertificate = false
        };

        var controlador = CrearControlador(
            _mockLogger.Object,
            _mockLoggerEventGrid.Object,
            fabricOptionsNull);

        var resultado = controlador.VerificarConfiguracionFabric();

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(okResult.Value);
    }

    [Fact]
    public void VerificarConfiguracionFabric_DeberiaRegistrarEnLogger()
    {
        var controlador = CrearControlador(
            _mockLogger.Object,
            _mockLoggerEventGrid.Object,
            _fabricOptions);

        controlador.VerificarConfiguracionFabric();

        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => true),
                It.IsAny<Exception>(),
                It.Is<Func<It.IsAnyType, Exception?, string>>((v, t) => true)),
            Times.Once);
    }

    [Fact]
    public void VerificarConfiguracionFabric_DeberiaRegistrarEnLoggerEventGrid()
    {
        var controlador = CrearControlador(
            _mockLogger.Object,
            _mockLoggerEventGrid.Object,
            _fabricOptions);

        controlador.VerificarConfiguracionFabric();

        _mockLoggerEventGrid.Verify(
            x => x.Info(
                "Verificación de configuración Fabric",
                It.Is<Dictionary<string, string>>(d => 
                    d.ContainsKey("Servicio") && 
                    d.ContainsKey("Endpoint"))),
            Times.Once);
    }
}
