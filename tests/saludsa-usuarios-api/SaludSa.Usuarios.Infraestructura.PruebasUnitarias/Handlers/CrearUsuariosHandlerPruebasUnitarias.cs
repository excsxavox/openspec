using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Infraestructura.Handlers;
using SaludSa.Usuarios.Infraestructura.Servicios;
using TipoUsuario = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.TipoUsuario;

namespace SaludSa.Usuarios.Infraestructura.PruebasUnitarias.Handlers;

/// <summary>
/// Pruebas unitarias para <see cref="CrearUsuariosHandler"/>.
/// </summary>
public class CrearUsuariosHandlerPruebasUnitarias
{
    private static ContextoProcesamiento CrearContexto(
        Mock<IBulkLoadJobRepositorio>? mockJobRepo = null,
        Mock<IBulkLoadServiceBusService>? mockServiceBus = null,
        Mock<IBulkLoadMapperService>? mockMapper = null,
        Mock<ICrearUsuarioCasoDeUso>? mockCrearUsuario = null)
    {
        mockJobRepo ??= new Mock<IBulkLoadJobRepositorio>();
        mockJobRepo.Setup(r => r.ActualizarAsync(It.IsAny<BulkLoadJob>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        mockServiceBus ??= new Mock<IBulkLoadServiceBusService>();
        mockServiceBus.Setup(s => s.PublicarEventoProgresoAsync(It.IsAny<PublicarEventoProgresoRequest>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        mockMapper ??= new Mock<IBulkLoadMapperService>();
        mockCrearUsuario ??= new Mock<ICrearUsuarioCasoDeUso>();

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
        var mockUsuarioRepo = new Mock<IUsuarioRepositorio>();
        var pasosProgreso = new List<ProgresoPasoDto>();
        var mockLogger = new Mock<ILogger>();
        mockLogger.Setup(l => l.IsEnabled(It.IsAny<LogLevel>())).Returns(true);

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
            email ?? "a@b.com",
            null,
            null,
            null,
            new List<Guid>());
    }

    private static CrearUsuarioSolicitud CrearSolicitud()
    {
        return new CrearUsuarioSolicitud(
            "Nombre",
            "Apellido",
            "1234567890",
            "a@b.com",
            true,
            Guid.NewGuid(),
            Guid.NewGuid(),
            null,
            null,
            Guid.NewGuid(),
            "CED",
            null);
    }

    private static UsuarioRespuesta CrearUsuarioRespuesta()
    {
        return new UsuarioRespuesta(
            Guid.NewGuid(),
            "a@b.com",
            "Nombre",
            "Apellido",
            "Nombre Apellido",
            "a@b.com",
            "1234567890",
            TipoUsuario.Interno,
            "Interno",
            Guid.NewGuid(),
            Guid.NewGuid(),
            true,
            DateTime.UtcNow,
            null,
            null,
            new List<LugarJerarquiaDto>(),
            Guid.NewGuid(),
            "CED",
            null);
    }

    [Fact]
    public async Task ProcesarAsync_SinFilasValidadasNiFilas_DeberiaRetornarExitosoConMensajeSinFilas()
    {
        var contexto = CrearContexto();
        contexto.Job.Progreso = 0;
        var filas = new List<FilaCargaMasivaDto>();
        var handler = new CrearUsuariosHandler();

        var resultado = await handler.ProcesarAsync(filas, contexto, CancellationToken.None);

        Assert.True(resultado.Exitoso);
        Assert.Empty(resultado.Errores);
        Assert.Contains("No hay filas", resultado.Mensaje ?? "", StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ProcesarAsync_ConMapeoNull_DeberiaRegistrarErrorYContinuar()
    {
        var mockMapper = new Mock<IBulkLoadMapperService>();
        mockMapper.Setup(m => m.MapearFilaAUsuarioAsync(It.IsAny<FilaCargaMasivaDto>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CrearUsuarioSolicitud?)null);
        var contexto = CrearContexto(mockMapper: mockMapper);
        contexto.Job.TotalFilas = 1;
        var filas = new List<FilaCargaMasivaDto> { CrearFila(1) };
        var handler = new CrearUsuariosHandler();

        var resultado = await handler.ProcesarAsync(filas, contexto, CancellationToken.None);

        Assert.False(resultado.Exitoso);
        Assert.Single(resultado.Errores);
        Assert.Contains("Mapeo", resultado.Errores[0].Campo);
    }

    [Fact]
    public async Task ProcesarAsync_ConCrearUsuarioLanzandoExcepcion_DeberiaRegistrarErrorDeProcesamiento()
    {
        var solicitud = CrearSolicitud();
        var mockMapper = new Mock<IBulkLoadMapperService>();
        mockMapper.Setup(m => m.MapearFilaAUsuarioAsync(It.IsAny<FilaCargaMasivaDto>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(solicitud);
        var mockCrearUsuario = new Mock<ICrearUsuarioCasoDeUso>();
        mockCrearUsuario.Setup(c => c.EjecutarAsync(It.IsAny<CrearUsuarioSolicitud>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error al crear usuario"));
        var contexto = CrearContexto(mockMapper: mockMapper, mockCrearUsuario: mockCrearUsuario);
        contexto.Job.TotalFilas = 1;
        var filas = new List<FilaCargaMasivaDto> { CrearFila(1) };
        var handler = new CrearUsuariosHandler();

        var resultado = await handler.ProcesarAsync(filas, contexto, CancellationToken.None);

        Assert.False(resultado.Exitoso);
        Assert.Single(resultado.Errores);
        Assert.Contains("Procesamiento", resultado.Errores[0].Campo);
        Assert.Contains("Error al crear usuario", resultado.Errores[0].Mensaje);
    }

    [Fact]
    public async Task ProcesarAsync_ConUnaFilaValida_DeberiaCrearUsuarioYRetornarExitoso()
    {
        var solicitud = CrearSolicitud();
        var mockMapper = new Mock<IBulkLoadMapperService>();
        mockMapper.Setup(m => m.MapearFilaAUsuarioAsync(It.IsAny<FilaCargaMasivaDto>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(solicitud);
        var mockCrearUsuario = new Mock<ICrearUsuarioCasoDeUso>();
        mockCrearUsuario.Setup(c => c.EjecutarAsync(It.IsAny<CrearUsuarioSolicitud>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearUsuarioRespuesta());
        var contexto = CrearContexto(mockMapper: mockMapper, mockCrearUsuario: mockCrearUsuario);
        contexto.Job.TotalFilas = 1;
        var filas = new List<FilaCargaMasivaDto> { CrearFila(1) };
        var handler = new CrearUsuariosHandler();

        var resultado = await handler.ProcesarAsync(filas, contexto, CancellationToken.None);

        Assert.True(resultado.Exitoso);
        Assert.Empty(resultado.Errores);
        mockCrearUsuario.Verify(c => c.EjecutarAsync(It.IsAny<CrearUsuarioSolicitud>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcesarAsync_UsaFilasValidadasDelContexto_SiEstanPresentes()
    {
        var solicitud = CrearSolicitud();
        var mockMapper = new Mock<IBulkLoadMapperService>();
        mockMapper.Setup(m => m.MapearFilaAUsuarioAsync(It.IsAny<FilaCargaMasivaDto>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(solicitud);
        var mockCrearUsuario = new Mock<ICrearUsuarioCasoDeUso>();
        mockCrearUsuario.Setup(c => c.EjecutarAsync(It.IsAny<CrearUsuarioSolicitud>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearUsuarioRespuesta());
        var contexto = CrearContexto(mockMapper: mockMapper, mockCrearUsuario: mockCrearUsuario);
        contexto.Job.TotalFilas = 1;
        var filasEntrada = new List<FilaCargaMasivaDto> { CrearFila(99, "otro@b.com") };
        var filasValidadas = new List<FilaCargaMasivaDto> { CrearFila(1, "a@b.com") };
        var contextoConFilasValidadas = contexto with { FilasValidadas = filasValidadas };
        var handler = new CrearUsuariosHandler();

        var resultado = await handler.ProcesarAsync(filasEntrada, contextoConFilasValidadas, CancellationToken.None);

        Assert.True(resultado.Exitoso);
        mockMapper.Verify(m => m.MapearFilaAUsuarioAsync(It.Is<FilaCargaMasivaDto>(f => f.NumeroFila == 1), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcesarAsync_ConErroresPreviosEnJob_DeberiaConsolidarErroresEnErroresJson()
    {
        var mockMapper = new Mock<IBulkLoadMapperService>();
        mockMapper.Setup(m => m.MapearFilaAUsuarioAsync(It.IsAny<FilaCargaMasivaDto>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CrearUsuarioSolicitud?)null);
        var contexto = CrearContexto(mockMapper: mockMapper);
        contexto.Job.TotalFilas = 1;
        contexto.Job.ErroresJson = null;
        var filas = new List<FilaCargaMasivaDto> { CrearFila(1) };
        var handler = new CrearUsuariosHandler();

        await handler.ProcesarAsync(filas, contexto, CancellationToken.None);

        Assert.NotNull(contexto.Job.ErroresJson);
        Assert.Contains("Mapeo", contexto.Job.ErroresJson);
    }
}
