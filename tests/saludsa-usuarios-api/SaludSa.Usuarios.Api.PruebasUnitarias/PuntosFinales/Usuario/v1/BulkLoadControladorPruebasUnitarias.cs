using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Api.PuntosFinales.Usuario.v1;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SolicitudBulkFormulario = SaludSa.Usuarios.Api.PuntosFinales.Usuario.v1.CrearBulkLoadJobRequest;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Api.PruebasUnitarias.PuntosFinales.Usuario.v1;

/// <summary>
/// Pruebas unitarias para <see cref="BulkLoadControlador"/> (jobs de carga masiva vía Excel).
/// </summary>
public class BulkLoadControladorPruebasUnitarias
{
    private readonly Mock<IBulkLoadJobService> _mockBulkLoadJobService = new();
    private readonly Mock<ILoggerPort> _mockLogger = new();

    private BulkLoadControlador CrearControlador()
    {
        return new BulkLoadControlador(_mockBulkLoadJobService.Object, _mockLogger.Object);
    }

    private static IFormFile CrearArchivoFormulario(byte[] contenido, string nombreArchivo = "usuarios.xlsx")
    {
        var ms = new MemoryStream(contenido);
        return new FormFile(ms, 0, contenido.Length, "Archivo", nombreArchivo);
    }

    [Fact]
    public async Task CrearJob_ArchivoNull_RetornaBadRequest()
    {
        var controlador = CrearControlador();
        var request = new SolicitudBulkFormulario
        {
            Archivo = null!,
            IdCompania = Guid.NewGuid()
        };

        var resultado = await controlador.CrearJob(request, default);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado.Result);
        Assert.NotNull(badRequest.Value);
        _mockBulkLoadJobService.Verify(
            s => s.CrearJobConArchivoAsync(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CrearJob_ArchivoVacio_RetornaBadRequest()
    {
        var controlador = CrearControlador();
        var archivoVacio = CrearArchivoFormulario(Array.Empty<byte>());
        var request = new SolicitudBulkFormulario
        {
            Archivo = archivoVacio,
            IdCompania = Guid.NewGuid()
        };

        var resultado = await controlador.CrearJob(request, default);

        Assert.IsType<BadRequestObjectResult>(resultado.Result);
        _mockBulkLoadJobService.Verify(
            s => s.CrearJobConArchivoAsync(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CrearJob_ArchivoValido_RetornaOkConRespuesta()
    {
        var idCompania = Guid.NewGuid();
        var bytes = new byte[] { 0x50, 0x4B, 0x03, 0x04 };
        var respuestaEsperada = new CrearBulkLoadJobResponse(
            "job-abc",
            EstadoBulkLoadJob.EnCola,
            DateTime.UtcNow,
            "https://api/estado/job-abc");

        _mockBulkLoadJobService
            .Setup(s => s.CrearJobConArchivoAsync(
                "carga.xlsx",
                It.Is<byte[]>(b => b.Length == bytes.Length && b.SequenceEqual(bytes)),
                idCompania,
                "sistema",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaEsperada);

        var controlador = CrearControlador();
        var request = new SolicitudBulkFormulario
        {
            Archivo = CrearArchivoFormulario(bytes, "carga.xlsx"),
            IdCompania = idCompania
        };

        var resultado = await controlador.CrearJob(request, default);

        var ok = Assert.IsType<OkObjectResult>(resultado.Result);
        Assert.Same(respuestaEsperada, ok.Value);
    }

    [Fact]
    public async Task CrearJob_ErrorAlCrearJob_LlamaCrearJobConErrorYRetornaOk()
    {
        var idCompania = Guid.NewGuid();
        var bytes = new byte[] { 1 };
        var respuestaError = new CrearBulkLoadJobResponse(
            "job-error",
            EstadoBulkLoadJob.Fallido,
            DateTime.UtcNow,
            "https://api/estado/job-error");

        _mockBulkLoadJobService
            .Setup(s => s.CrearJobConArchivoAsync(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("fallo blob"));

        _mockBulkLoadJobService
            .Setup(s => s.CrearJobConErrorAsync(
                It.Is<string>(m => m.Contains("fallo blob", StringComparison.Ordinal)),
                "fallo.xlsx",
                idCompania,
                "sistema",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaError);

        var controlador = CrearControlador();
        var request = new SolicitudBulkFormulario
        {
            Archivo = CrearArchivoFormulario(bytes, "fallo.xlsx"),
            IdCompania = idCompania
        };

        var resultado = await controlador.CrearJob(request, default);

        var ok = Assert.IsType<OkObjectResult>(resultado.Result);
        Assert.Same(respuestaError, ok.Value);
        _mockLogger.Verify(
            l => l.Error("Error al crear job de carga masiva", It.IsAny<InvalidOperationException>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerEstado_JobNoExiste_RetornaNotFound()
    {
        _mockBulkLoadJobService
            .Setup(s => s.ObtenerEstadoAsync("missing", It.IsAny<CancellationToken>()))
            .ReturnsAsync((EstadoBulkLoadJobResponse?)null);

        var controlador = CrearControlador();
        var resultado = await controlador.ObtenerEstado("missing", default);

        Assert.IsType<NotFoundObjectResult>(resultado.Result);
    }

    [Fact]
    public async Task ObtenerEstado_JobExiste_RetornaOk()
    {
        var estado = new EstadoBulkLoadJobResponse(
            "job-1",
            EstadoBulkLoadJob.Procesando,
            DateTime.UtcNow,
            DateTime.UtcNow,
            null,
            50,
            null,
            0,
            0,
            0,
            null);

        _mockBulkLoadJobService
            .Setup(s => s.ObtenerEstadoAsync("job-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(estado);

        var controlador = CrearControlador();
        var resultado = await controlador.ObtenerEstado("job-1", default);

        var ok = Assert.IsType<OkObjectResult>(resultado.Result);
        Assert.Same(estado, ok.Value);
    }

    [Fact]
    public async Task ObtenerEstado_ErrorServicio_Retorna500()
    {
        _mockBulkLoadJobService
            .Setup(s => s.ObtenerEstadoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("db"));

        var controlador = CrearControlador();
        var resultado = await controlador.ObtenerEstado("x", default);

        var error = Assert.IsType<ObjectResult>(resultado.Result);
        Assert.Equal(500, error.StatusCode);
        _mockLogger.Verify(l => l.Error("Error al obtener estado del job", It.IsAny<InvalidOperationException>()), Times.Once);
    }

    [Fact]
    public async Task ReintentarJobsAtascados_Exito_RetornaOkConCantidad()
    {
        _mockBulkLoadJobService
            .Setup(s => s.ReintentarJobsAtascadosAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(3);

        var controlador = CrearControlador();
        var resultado = await controlador.ReintentarJobsAtascados(7, default);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
    }

    [Fact]
    public async Task ReintentarJobsAtascados_Error_Retorna500()
    {
        _mockBulkLoadJobService
            .Setup(s => s.ReintentarJobsAtascadosAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException());

        var controlador = CrearControlador();
        var resultado = await controlador.ReintentarJobsAtascados(5, default);

        var error = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, error.StatusCode);
    }

    [Fact]
    public async Task EjecutarJob_ReenvioExitoso_RetornaOk()
    {
        _mockBulkLoadJobService
            .Setup(s => s.ReenviarJobAsync("j1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var controlador = CrearControlador();
        var resultado = await controlador.EjecutarJob("j1", default);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
    }

    [Fact]
    public async Task EjecutarJob_FalloYJobDesconocido_RetornaBadRequest()
    {
        _mockBulkLoadJobService
            .Setup(s => s.ReenviarJobAsync("j2", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _mockBulkLoadJobService
            .Setup(s => s.ObtenerEstadoAsync("j2", It.IsAny<CancellationToken>()))
            .ReturnsAsync((EstadoBulkLoadJobResponse?)null);

        var controlador = CrearControlador();
        var resultado = await controlador.EjecutarJob("j2", default);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
    }

    [Fact]
    public async Task EjecutarJob_FalloYEstadoCompletado_RetornaBadRequestConMensaje()
    {
        var estado = new EstadoBulkLoadJobResponse(
            "j3",
            EstadoBulkLoadJob.Completado,
            DateTime.UtcNow,
            null,
            DateTime.UtcNow,
            100,
            null,
            0,
            0,
            0,
            null);

        _mockBulkLoadJobService
            .Setup(s => s.ReenviarJobAsync("j3", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _mockBulkLoadJobService
            .Setup(s => s.ObtenerEstadoAsync("j3", It.IsAny<CancellationToken>()))
            .ReturnsAsync(estado);

        var controlador = CrearControlador();
        var resultado = await controlador.EjecutarJob("j3", default);

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    [Fact]
    public async Task EjecutarJob_ErrorServicio_Retorna500()
    {
        _mockBulkLoadJobService
            .Setup(s => s.ReenviarJobAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("cola"));

        var controlador = CrearControlador();
        var resultado = await controlador.EjecutarJob("jx", default);

        var error = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, error.StatusCode);
    }

    [Fact]
    public async Task ReenviarJob_DelegaMismaLogicaQueEjecutar()
    {
        _mockBulkLoadJobService
            .Setup(s => s.ReenviarJobAsync("same", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var controlador = CrearControlador();
        var resultado = await controlador.ReenviarJob("same", default);

        Assert.IsType<OkObjectResult>(resultado);
        _mockBulkLoadJobService.Verify(s => s.ReenviarJobAsync("same", It.IsAny<CancellationToken>()), Times.Once);
    }
}
