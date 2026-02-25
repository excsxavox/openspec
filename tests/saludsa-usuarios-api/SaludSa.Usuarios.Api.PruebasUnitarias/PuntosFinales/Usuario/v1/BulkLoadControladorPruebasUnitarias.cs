using Moq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Api.PuntosFinales.Usuario.v1;
using CrearBulkLoadJobRequestForm = SaludSa.Usuarios.Api.PuntosFinales.Usuario.v1.CrearBulkLoadJobRequest;

namespace SaludSa.Usuarios.Api.PruebasUnitarias.PuntosFinales.Usuario.v1;

/// <summary>
/// Pruebas unitarias para <see cref="BulkLoadControlador"/>.
/// </summary>
public class BulkLoadControladorPruebasUnitarias
{
    private readonly Mock<IBulkLoadJobService> _mockBulkLoadJobService;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly BulkLoadControlador _controlador;

    public BulkLoadControladorPruebasUnitarias()
    {
        _mockBulkLoadJobService = new Mock<IBulkLoadJobService>();
        _mockLogger = new Mock<ILoggerPort>();
        _controlador = new BulkLoadControlador(_mockBulkLoadJobService.Object, _mockLogger.Object);
        _controlador.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
    }

    [Fact]
    public void Constructor_ConBulkLoadJobServiceNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new BulkLoadControlador(null!, _mockLogger.Object));
        Assert.Equal("bulkLoadJobService", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new BulkLoadControlador(_mockBulkLoadJobService.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task CrearJob_ConArchivoNull_DeberiaRetornarBadRequest()
    {
        var request = new CrearBulkLoadJobRequestForm
        {
            Archivo = null!,
            IdCompania = Guid.NewGuid()
        };

        var resultado = await _controlador.CrearJob(request, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado.Result);
        Assert.NotNull(badRequest.Value);
        _mockBulkLoadJobService.Verify(
            s => s.CrearJobConArchivoAsync(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CrearJob_ConArchivoLongitudCero_DeberiaRetornarBadRequest()
    {
        var mockArchivo = new Mock<IFormFile>();
        mockArchivo.Setup(f => f.Length).Returns(0);
        mockArchivo.Setup(f => f.FileName).Returns("test.xlsx");
        var request = new CrearBulkLoadJobRequestForm
        {
            Archivo = mockArchivo.Object,
            IdCompania = Guid.NewGuid()
        };

        var resultado = await _controlador.CrearJob(request, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado.Result);
        _mockBulkLoadJobService.Verify(
            s => s.CrearJobConArchivoAsync(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerEstado_CuandoJobNoEncontrado_DeberiaRetornarNotFound()
    {
        _mockBulkLoadJobService
            .Setup(s => s.ObtenerEstadoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((EstadoBulkLoadJobResponse?)null);

        var resultado = await _controlador.ObtenerEstado("job-inexistente", CancellationToken.None);

        var notFound = Assert.IsType<NotFoundObjectResult>(resultado.Result);
        Assert.NotNull(notFound.Value);
    }

    [Fact]
    public async Task ObtenerEstado_CuandoJobExiste_DeberiaRetornarOk()
    {
        var estado = new EstadoBulkLoadJobResponse(
            "job-1",
            EstadoBulkLoadJob.Completado,
            DateTime.UtcNow,
            null,
            DateTime.UtcNow,
            100,
            "Completado",
            10,
            10,
            0,
            null);
        _mockBulkLoadJobService
            .Setup(s => s.ObtenerEstadoAsync("job-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(estado);

        var resultado = await _controlador.ObtenerEstado("job-1", CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado.Result);
        Assert.Same(estado, ok.Value);
    }

    [Fact]
    public async Task ReintentarJobsAtascados_DeberiaRetornarOkConCantidad()
    {
        _mockBulkLoadJobService
            .Setup(s => s.ReintentarJobsAtascadosAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);

        var resultado = await _controlador.ReintentarJobsAtascados(5, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
    }
}
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Api.PuntosFinales.Usuario.v1;
using SaludSa.Usuarios.Infraestructura.Servicios;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Api.PruebasUnitarias.PuntosFinales.Usuario.v1;

/// <summary>
/// Pruebas unitarias para <see cref="BulkLoadControlador"/>.
/// </summary>
public class BulkLoadControladorPruebasUnitarias
{
    private readonly BulkLoadJobService _bulkLoadJobService;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly BulkLoadControlador _controlador;

    public BulkLoadControladorPruebasUnitarias()
    {
        var mockJobRepositorio = new Mock<IBulkLoadJobRepositorio>();
        var mockServiceBus = new Mock<IBulkLoadServiceBusService>();
        var mockBlobStorage = new Mock<IBlobStorageService>();
        _bulkLoadJobService = new BulkLoadJobService(
            mockJobRepositorio.Object,
            mockServiceBus.Object,
            mockBlobStorage.Object,
            NullLogger<BulkLoadJobService>.Instance);
        _mockLogger = new Mock<ILoggerPort>();
        _controlador = new BulkLoadControlador(_bulkLoadJobService, _mockLogger.Object);
    }

    [Fact]
    public async Task CrearJob_CuandoArchivoEsNull_DeberiaRetornarBadRequest()
    {
        var request = new SaludSa.Usuarios.Api.PuntosFinales.Usuario.v1.CrearBulkLoadJobRequest
        {
            Archivo = null!,
            IdCompania = Guid.NewGuid()
        };

        var resultado = await _controlador.CrearJob(request, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado.Result);
        Assert.NotNull(badRequest.Value);
    }

    [Fact]
    public async Task CrearJob_CuandoArchivoLengthCero_DeberiaRetornarBadRequest()
    {
        var stream = new MemoryStream();
        var formFile = new FormFile(stream, 0, 0, "Archivo", "test.xlsx")
        {
            Headers = new HeaderDictionary()
        };
        var request = new SaludSa.Usuarios.Api.PuntosFinales.Usuario.v1.CrearBulkLoadJobRequest
        {
            Archivo = formFile,
            IdCompania = Guid.NewGuid()
        };

        var resultado = await _controlador.CrearJob(request, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado.Result);
        Assert.NotNull(badRequest.Value);
    }
}
