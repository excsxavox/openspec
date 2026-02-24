using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Infraestructura.Handlers;
using SaludSa.Usuarios.Infraestructura.Servicios;

namespace SaludSa.Usuarios.Infraestructura.PruebasUnitarias.Handlers;

/// <summary>
/// Pruebas unitarias para <see cref="ValidarUsuariosExistentesHandler"/>.
/// </summary>
public class ValidarUsuariosExistentesHandlerPruebasUnitarias
{
    private static ContextoProcesamiento CrearContexto(
        Mock<IBulkLoadJobRepositorio>? mockJobRepo = null,
        Mock<IBulkLoadServiceBusService>? mockServiceBus = null,
        Mock<IUsuarioRepositorio>? mockUsuarioRepo = null,
        Mock<ILogger>? mockLogger = null)
    {
        mockJobRepo ??= new Mock<IBulkLoadJobRepositorio>();
        mockJobRepo.Setup(r => r.ActualizarAsync(It.IsAny<BulkLoadJob>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        mockServiceBus ??= new Mock<IBulkLoadServiceBusService>();
        mockServiceBus.Setup(s => s.PublicarEventoProgresoAsync(It.IsAny<PublicarEventoProgresoRequest>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        mockServiceBus.Setup(s => s.PublicarEventoFallidoAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<List<ErrorValidacionDto>?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        mockUsuarioRepo ??= new Mock<IUsuarioRepositorio>();
        mockLogger ??= new Mock<ILogger>();
        mockLogger.Setup(l => l.IsEnabled(It.IsAny<LogLevel>())).Returns(true);

        var idCompania = Guid.NewGuid();
        var job = new BulkLoadJob
        {
            Id = Guid.NewGuid().ToString(),
            IdCompania = idCompania,
            Estado = EstadoBulkLoadJob.Procesando,
            Progreso = 0,
            TotalFilas = 0,
            FilasExitosas = 0,
            FilasConErrores = 0
        };
        var mockMapper = new Mock<IBulkLoadMapperService>();
        var mockCrearUsuario = new Mock<ICrearUsuarioCasoDeUso>();
        var pasosProgreso = new List<ProgresoPasoDto>();

        return new ContextoProcesamiento(
            idCompania,
            job,
            mockJobRepo.Object,
            mockServiceBus.Object,
            mockMapper.Object,
            mockCrearUsuario.Object,
            mockUsuarioRepo.Object,
            pasosProgreso,
            mockLogger.Object,
            null);
    }

    private static FilaCargaMasivaDto CrearFila(int numeroFila, string? email = null)
    {
        return new FilaCargaMasivaDto(
            numeroFila,
            "Nombre",
            "Apellido",
            "CED",
            "1234567890",
            email,
            null,
            null,
            null,
            new List<Guid>());
    }

    [Fact]
    public async Task ProcesarAsync_SinUsuariosExistentes_DeberiaRetornarResultadoExitoso()
    {
        var mockUsuarioRepo = new Mock<IUsuarioRepositorio>();
        mockUsuarioRepo.Setup(r => r.ExistePorCorreoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var contexto = CrearContexto(mockUsuarioRepo: mockUsuarioRepo);
        contexto.Job.TotalFilas = 2;
        var filas = new List<FilaCargaMasivaDto>
        {
            CrearFila(1, "a@b.com"),
            CrearFila(2, "b@c.com")
        };
        var handler = new ValidarUsuariosExistentesHandler();

        var resultado = await handler.ProcesarAsync(filas, contexto, CancellationToken.None);

        Assert.True(resultado.Exitoso);
        Assert.Empty(resultado.Errores);
        Assert.NotNull(resultado.Mensaje);
        mockUsuarioRepo.Verify(r => r.ExistePorCorreoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task ProcesarAsync_ConUsuarioExistentePorEmail_DeberiaRetornarResultadoFallido()
    {
        var mockUsuarioRepo = new Mock<IUsuarioRepositorio>();
        mockUsuarioRepo.Setup(r => r.ExistePorCorreoAsync("existente@b.com", It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var mockJobRepo = new Mock<IBulkLoadJobRepositorio>();
        mockJobRepo.Setup(r => r.ActualizarAsync(It.IsAny<BulkLoadJob>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var mockServiceBus = new Mock<IBulkLoadServiceBusService>();
        mockServiceBus.Setup(s => s.PublicarEventoProgresoAsync(It.IsAny<PublicarEventoProgresoRequest>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        mockServiceBus.Setup(s => s.PublicarEventoFallidoAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<List<ErrorValidacionDto>?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var contexto = CrearContexto(mockJobRepo: mockJobRepo, mockServiceBus: mockServiceBus, mockUsuarioRepo: mockUsuarioRepo);
        contexto.Job.TotalFilas = 1;
        var filas = new List<FilaCargaMasivaDto> { CrearFila(1, "existente@b.com") };
        var handler = new ValidarUsuariosExistentesHandler();

        var resultado = await handler.ProcesarAsync(filas, contexto, CancellationToken.None);

        Assert.False(resultado.Exitoso);
        Assert.Single(resultado.Errores);
        Assert.Contains("existente", resultado.Errores[0].Mensaje, StringComparison.OrdinalIgnoreCase);
        mockServiceBus.Verify(s => s.PublicarEventoFallidoAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<List<ErrorValidacionDto>?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcesarAsync_FilaSinEmail_NoDeberiaConsultarRepositorioPorCorreo()
    {
        var mockUsuarioRepo = new Mock<IUsuarioRepositorio>();
        var contexto = CrearContexto(mockUsuarioRepo: mockUsuarioRepo);
        contexto.Job.TotalFilas = 1;
        var filas = new List<FilaCargaMasivaDto> { CrearFila(1, null) };
        var handler = new ValidarUsuariosExistentesHandler();

        await handler.ProcesarAsync(filas, contexto, CancellationToken.None);

        mockUsuarioRepo.Verify(r => r.ExistePorCorreoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ProcesarAsync_CuandoRepositorioLanzaExcepcion_DeberiaIncluirErrorEnResultado()
    {
        var mockUsuarioRepo = new Mock<IUsuarioRepositorio>();
        mockUsuarioRepo.Setup(r => r.ExistePorCorreoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));
        var contexto = CrearContexto(mockUsuarioRepo: mockUsuarioRepo);
        contexto.Job.TotalFilas = 1;
        var filas = new List<FilaCargaMasivaDto> { CrearFila(1, "a@b.com") };
        var handler = new ValidarUsuariosExistentesHandler();

        var resultado = await handler.ProcesarAsync(filas, contexto, CancellationToken.None);

        Assert.False(resultado.Exitoso);
        Assert.Single(resultado.Errores);
        Assert.Contains("Error de conexión", resultado.Errores[0].Mensaje);
    }

    [Fact]
    public async Task ProcesarAsync_Exitoso_DeberiaActualizarProgresoYJob()
    {
        var mockJobRepo = new Mock<IBulkLoadJobRepositorio>();
        mockJobRepo.Setup(r => r.ActualizarAsync(It.IsAny<BulkLoadJob>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var mockUsuarioRepo = new Mock<IUsuarioRepositorio>();
        mockUsuarioRepo.Setup(r => r.ExistePorCorreoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var contexto = CrearContexto(mockJobRepo: mockJobRepo, mockUsuarioRepo: mockUsuarioRepo);
        contexto.Job.TotalFilas = 1;
        var filas = new List<FilaCargaMasivaDto> { CrearFila(1, "a@b.com") };
        var handler = new ValidarUsuariosExistentesHandler();

        await handler.ProcesarAsync(filas, contexto, CancellationToken.None);

        mockJobRepo.Verify(r => r.ActualizarAsync(It.IsAny<BulkLoadJob>(), It.IsAny<CancellationToken>()), Times.AtLeastOnce);
    }
}
