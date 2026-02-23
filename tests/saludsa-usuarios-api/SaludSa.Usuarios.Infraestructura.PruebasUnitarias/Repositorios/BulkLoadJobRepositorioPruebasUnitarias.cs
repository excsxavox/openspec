using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Infraestructura.Repositorios;

namespace SaludSa.Usuarios.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="BulkLoadJobRepositorio"/>.
/// </summary>
public class BulkLoadJobRepositorioPruebasUnitarias
{
    private static BulkLoadJob CrearJob(string id, EstadoBulkLoadJob estado, DateTime? fechaCreacion = null)
    {
        var job = new BulkLoadJob
        {
            Id = id,
            IdCompania = Guid.NewGuid(),
            NombreArchivo = "test.xlsx",
            RutaBlob = "ruta/test.xlsx",
            Estado = estado,
            FechaCreacion = fechaCreacion ?? DateTime.UtcNow,
            Progreso = 0,
            TotalFilas = 0,
            FilasExitosas = 0,
            FilasConErrores = 0,
            UsuarioCreacion = "test"
        };
        return job;
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new BulkLoadJobRepositorio(null!));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task CrearAsync_Exitoso_DeberiaAlmacenarYRetornarJob()
    {
        var mockLogger = new Mock<ILogger<BulkLoadJobRepositorio>>();
        mockLogger.Setup(l => l.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
        var repositorio = new BulkLoadJobRepositorio(mockLogger.Object);
        var job = CrearJob("job-1", EstadoBulkLoadJob.EnCola);

        var resultado = await repositorio.CrearAsync(job, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal("job-1", resultado.Id);
        var obtenido = await repositorio.ObtenerPorIdAsync("job-1", CancellationToken.None);
        Assert.NotNull(obtenido);
        Assert.Equal(EstadoBulkLoadJob.EnCola, obtenido.Estado);
    }

    [Fact]
    public async Task ObtenerPorIdAsync_CuandoJobExiste_DeberiaRetornarJob()
    {
        var mockLogger = new Mock<ILogger<BulkLoadJobRepositorio>>();
        var repositorio = new BulkLoadJobRepositorio(mockLogger.Object);
        var job = CrearJob("job-2", EstadoBulkLoadJob.Procesando);
        await repositorio.CrearAsync(job, CancellationToken.None);

        var resultado = await repositorio.ObtenerPorIdAsync("job-2", CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal("job-2", resultado.Id);
        Assert.Equal(EstadoBulkLoadJob.Procesando, resultado.Estado);
    }

    [Fact]
    public async Task ObtenerPorIdAsync_CuandoJobNoExiste_DeberiaRetornarNull()
    {
        var mockLogger = new Mock<ILogger<BulkLoadJobRepositorio>>();
        var repositorio = new BulkLoadJobRepositorio(mockLogger.Object);

        var resultado = await repositorio.ObtenerPorIdAsync("inexistente", CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ActualizarAsync_CuandoJobExiste_DeberiaActualizarEnMemoria()
    {
        var mockLogger = new Mock<ILogger<BulkLoadJobRepositorio>>();
        var repositorio = new BulkLoadJobRepositorio(mockLogger.Object);
        var job = CrearJob("job-3", EstadoBulkLoadJob.EnCola);
        await repositorio.CrearAsync(job, CancellationToken.None);
        job.Estado = EstadoBulkLoadJob.Procesando;
        job.Progreso = 50;

        await repositorio.ActualizarAsync(job, CancellationToken.None);

        var obtenido = await repositorio.ObtenerPorIdAsync("job-3", CancellationToken.None);
        Assert.NotNull(obtenido);
        Assert.Equal(EstadoBulkLoadJob.Procesando, obtenido.Estado);
        Assert.Equal(50, obtenido.Progreso);
    }

    [Fact]
    public async Task ActualizarAsync_CuandoJobNoExiste_NoDeberiaLanzar()
    {
        var mockLogger = new Mock<ILogger<BulkLoadJobRepositorio>>();
        var repositorio = new BulkLoadJobRepositorio(mockLogger.Object);
        var job = CrearJob("no-existe", EstadoBulkLoadJob.Completado);

        await repositorio.ActualizarAsync(job, CancellationToken.None);

        var obtenido = await repositorio.ObtenerPorIdAsync("no-existe", CancellationToken.None);
        Assert.Null(obtenido);
    }

    [Fact]
    public async Task ObtenerJobsPendientesAsync_DeberiaRetornarSoloEnColaOProcesando()
    {
        var mockLogger = new Mock<ILogger<BulkLoadJobRepositorio>>();
        var repositorio = new BulkLoadJobRepositorio(mockLogger.Object);
        await repositorio.CrearAsync(CrearJob("j1", EstadoBulkLoadJob.EnCola), CancellationToken.None);
        await repositorio.CrearAsync(CrearJob("j2", EstadoBulkLoadJob.Procesando), CancellationToken.None);
        await repositorio.CrearAsync(CrearJob("j3", EstadoBulkLoadJob.Completado), CancellationToken.None);
        await repositorio.CrearAsync(CrearJob("j4", EstadoBulkLoadJob.Fallido), CancellationToken.None);

        var resultado = await repositorio.ObtenerJobsPendientesAsync(CancellationToken.None);

        Assert.Equal(2, resultado.Count);
        Assert.Contains(resultado, j => j.Id == "j1");
        Assert.Contains(resultado, j => j.Id == "j2");
    }

    [Fact]
    public async Task EliminarJobsAntiguosAsync_DeberiaEliminarSoloLosAntiguos()
    {
        var mockLogger = new Mock<ILogger<BulkLoadJobRepositorio>>();
        var repositorio = new BulkLoadJobRepositorio(mockLogger.Object);
        var hace20Dias = DateTime.UtcNow.AddDays(-20);
        var jobAntiguo = CrearJob("antiguo", EstadoBulkLoadJob.Completado, hace20Dias);
        var jobReciente = CrearJob("reciente", EstadoBulkLoadJob.Completado, DateTime.UtcNow.AddDays(-1));
        await repositorio.CrearAsync(jobAntiguo, CancellationToken.None);
        await repositorio.CrearAsync(jobReciente, CancellationToken.None);

        await repositorio.EliminarJobsAntiguosAsync(10, CancellationToken.None);

        Assert.Null(await repositorio.ObtenerPorIdAsync("antiguo", CancellationToken.None));
        Assert.NotNull(await repositorio.ObtenerPorIdAsync("reciente", CancellationToken.None));
    }
}
