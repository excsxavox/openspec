using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Infraestructura.Servicios;

namespace SaludSa.Usuarios.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="BulkLoadJobService"/>.
/// </summary>
public class BulkLoadJobServicePruebasUnitarias
{
    private readonly Mock<IBulkLoadJobRepositorio> _mockJobRepositorio;
    private readonly Mock<IBulkLoadServiceBusService> _mockServiceBus;
    private readonly Mock<IBlobStorageService> _mockBlobStorage;
    private readonly Mock<ILogger<BulkLoadJobService>> _mockLogger;

    public BulkLoadJobServicePruebasUnitarias()
    {
        _mockJobRepositorio = new Mock<IBulkLoadJobRepositorio>();
        _mockServiceBus = new Mock<IBulkLoadServiceBusService>();
        _mockBlobStorage = new Mock<IBlobStorageService>();
        _mockLogger = new Mock<ILogger<BulkLoadJobService>>();
        _mockLogger.Setup(l => l.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
    }

    private BulkLoadJobService CrearServicio()
    {
        return new BulkLoadJobService(
            _mockJobRepositorio.Object,
            _mockServiceBus.Object,
            _mockBlobStorage.Object,
            _mockLogger.Object);
    }

    private static BulkLoadJob CrearJob(string id, EstadoBulkLoadJob estado, DateTime? fechaInicio = null)
    {
        return new BulkLoadJob
        {
            Id = id,
            NombreArchivo = "test.xlsx",
            RutaBlob = "ruta",
            Estado = estado,
            FechaCreacion = DateTime.UtcNow.AddMinutes(-15),
            FechaInicio = fechaInicio,
            Progreso = 0,
            IdCompania = Guid.NewGuid(),
            UsuarioCreacion = "test"
        };
    }

    [Fact]
    public void Constructor_ConJobRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new BulkLoadJobService(null!, _mockServiceBus.Object, _mockBlobStorage.Object, _mockLogger.Object));
        Assert.Equal("jobRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServiceBusNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new BulkLoadJobService(_mockJobRepositorio.Object, null!, _mockBlobStorage.Object, _mockLogger.Object));
        Assert.Equal("serviceBusService", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConBlobStorageNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new BulkLoadJobService(_mockJobRepositorio.Object, _mockServiceBus.Object, null!, _mockLogger.Object));
        Assert.Equal("blobStorageService", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new BulkLoadJobService(_mockJobRepositorio.Object, _mockServiceBus.Object, _mockBlobStorage.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task CrearJobAsync_Exito_DeberiaRetornarResponseYEncolar()
    {
        var request = new CrearBulkLoadJobRequest("archivo.xlsx", "ruta/blob");
        var idCompania = Guid.NewGuid();

        var servicio = CrearServicio();
        var resultado = await servicio.CrearJobAsync(request, idCompania, "usuario", CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.JobId);
        Assert.Equal(EstadoBulkLoadJob.EnCola, resultado.Estado);
        _mockJobRepositorio.Verify(r => r.CrearAsync(It.IsAny<BulkLoadJob>(), It.IsAny<CancellationToken>()), Times.Once);
        _mockServiceBus.Verify(s => s.EnviarJobParaProcesarAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CrearJobConErrorAsync_Exito_DeberiaRetornarResponseConEstadoFallido()
    {
        var servicio = CrearServicio();
        var resultado = await servicio.CrearJobConErrorAsync("Error de validación", "archivo.xlsx", Guid.NewGuid(), "sistema", CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.JobId);
        Assert.Equal(EstadoBulkLoadJob.Fallido, resultado.Estado);
        _mockJobRepositorio.Verify(r => r.CrearAsync(It.IsAny<BulkLoadJob>(), It.IsAny<CancellationToken>()), Times.Once);
        _mockServiceBus.Verify(s => s.EnviarJobParaProcesarAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ObtenerEstadoAsync_JobNull_DeberiaRetornarNull()
    {
        _mockJobRepositorio
            .Setup(r => r.ObtenerPorIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((BulkLoadJob?)null);

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerEstadoAsync("job-1", CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerEstadoAsync_JobExiste_DeberiaRetornarEstado()
    {
        var job = CrearJob("job-1", EstadoBulkLoadJob.Procesando);
        _mockJobRepositorio
            .Setup(r => r.ObtenerPorIdAsync("job-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(job);

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerEstadoAsync("job-1", CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal("job-1", resultado.JobId);
        Assert.Equal(EstadoBulkLoadJob.Procesando, resultado.Estado);
    }

    [Fact]
    public async Task ReenviarJobAsync_JobNull_DeberiaRetornarFalse()
    {
        _mockJobRepositorio
            .Setup(r => r.ObtenerPorIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((BulkLoadJob?)null);

        var servicio = CrearServicio();
        var resultado = await servicio.ReenviarJobAsync("job-1", CancellationToken.None);

        Assert.False(resultado);
    }

    [Fact]
    public async Task ReenviarJobAsync_JobEnCola_DeberiaReenviarYRetornarTrue()
    {
        var job = CrearJob("job-1", EstadoBulkLoadJob.EnCola);
        _mockJobRepositorio
            .Setup(r => r.ObtenerPorIdAsync("job-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(job);
        _mockJobRepositorio
            .Setup(r => r.ActualizarAsync(It.IsAny<BulkLoadJob>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var servicio = CrearServicio();
        var resultado = await servicio.ReenviarJobAsync("job-1", CancellationToken.None);

        Assert.True(resultado);
        _mockServiceBus.Verify(s => s.EnviarJobParaProcesarAsync("job-1", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ReenviarJobAsync_JobFallido_DeberiaReenviarYRetornarTrue()
    {
        var job = CrearJob("job-1", EstadoBulkLoadJob.Fallido);
        _mockJobRepositorio
            .Setup(r => r.ObtenerPorIdAsync("job-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(job);
        _mockJobRepositorio
            .Setup(r => r.ActualizarAsync(It.IsAny<BulkLoadJob>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var servicio = CrearServicio();
        var resultado = await servicio.ReenviarJobAsync("job-1", CancellationToken.None);

        Assert.True(resultado);
    }

    [Fact]
    public async Task ReenviarJobAsync_JobProcesandoAtascadoMasDe10Min_DeberiaReenviarYRetornarTrue()
    {
        var job = CrearJob("job-1", EstadoBulkLoadJob.Procesando, DateTime.UtcNow.AddMinutes(-15));
        _mockJobRepositorio
            .Setup(r => r.ObtenerPorIdAsync("job-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(job);
        _mockJobRepositorio
            .Setup(r => r.ActualizarAsync(It.IsAny<BulkLoadJob>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var servicio = CrearServicio();
        var resultado = await servicio.ReenviarJobAsync("job-1", CancellationToken.None);

        Assert.True(resultado);
    }

    [Fact]
    public async Task ReenviarJobAsync_JobCompletado_DeberiaRetornarFalse()
    {
        var job = CrearJob("job-1", EstadoBulkLoadJob.Completado);
        _mockJobRepositorio
            .Setup(r => r.ObtenerPorIdAsync("job-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(job);

        var servicio = CrearServicio();
        var resultado = await servicio.ReenviarJobAsync("job-1", CancellationToken.None);

        Assert.False(resultado);
        _mockServiceBus.Verify(s => s.EnviarJobParaProcesarAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ReintentarJobsAtascadosAsync_SinJobsAtascados_DeberiaRetornarCero()
    {
        _mockJobRepositorio
            .Setup(r => r.ObtenerJobsPendientesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<BulkLoadJob>());

        var servicio = CrearServicio();
        var resultado = await servicio.ReintentarJobsAtascadosAsync(5, CancellationToken.None);

        Assert.Equal(0, resultado);
    }

    [Fact]
    public async Task ReintentarJobsAtascadosAsync_ConJobAtascadoEnCola_DeberiaReintentarYRetornarUno()
    {
        var job = CrearJob("job-1", EstadoBulkLoadJob.EnCola);
        job.FechaCreacion = DateTime.UtcNow.AddMinutes(-10);
        _mockJobRepositorio
            .Setup(r => r.ObtenerJobsPendientesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<BulkLoadJob> { job });
        _mockJobRepositorio
            .Setup(r => r.ActualizarAsync(It.IsAny<BulkLoadJob>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var servicio = CrearServicio();
        var resultado = await servicio.ReintentarJobsAtascadosAsync(5, CancellationToken.None);

        Assert.Equal(1, resultado);
        _mockServiceBus.Verify(s => s.EnviarJobParaProcesarAsync("job-1", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CrearJobConArchivoAsync_Exito_DeberiaSubirBlobCrearJobYEncolar()
    {
        _mockBlobStorage
            .Setup(b => b.SubirArchivoAsync(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("bulk-load/archivo.xlsx");
        _mockJobRepositorio
            .Setup(r => r.CrearAsync(It.IsAny<BulkLoadJob>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((BulkLoadJob j, CancellationToken _) => j);

        var servicio = CrearServicio();
        var resultado = await servicio.CrearJobConArchivoAsync(
            "archivo.xlsx", new byte[] { 1, 2, 3 }, Guid.NewGuid(), "usuario", CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.JobId);
        Assert.Equal(EstadoBulkLoadJob.EnCola, resultado.Estado);
        _mockBlobStorage.Verify(b => b.SubirArchivoAsync("archivo.xlsx", It.IsAny<byte[]>(), "bulk-load", It.IsAny<CancellationToken>()), Times.Once);
        _mockServiceBus.Verify(s => s.EnviarJobParaProcesarAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
