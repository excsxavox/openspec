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
/// Handler de prueba que retorna resultado configurable para probar la cadena.
/// </summary>
internal sealed class HandlerPruebaExitoso : ProcesamientoHandlerBase
{
    protected override Task<ResultadoProcesamiento> ProcesarEspecificoAsync(
        List<FilaCargaMasivaDto> filas,
        ContextoProcesamiento contexto,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(new ResultadoProcesamiento(true, new List<ErrorValidacionDto>(), "OK"));
    }
}

/// <summary>
/// Handler de prueba que retorna fallo para probar que no se invoca el siguiente.
/// </summary>
internal sealed class HandlerPruebaFallido : ProcesamientoHandlerBase
{
    private readonly List<ErrorValidacionDto> _errores;

    public HandlerPruebaFallido(List<ErrorValidacionDto>? errores = null)
    {
        _errores = errores ?? new List<ErrorValidacionDto> { new ErrorValidacionDto(1, "Campo", "Error prueba") };
    }

    protected override Task<ResultadoProcesamiento> ProcesarEspecificoAsync(
        List<FilaCargaMasivaDto> filas,
        ContextoProcesamiento contexto,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(new ResultadoProcesamiento(false, _errores, "Fallido"));
    }
}

/// <summary>
/// Pruebas unitarias para la cadena de responsabilidad en <see cref="ProcesamientoHandlerBase"/>.
/// </summary>
public class ProcesamientoHandlerBasePruebasUnitarias
{
    private static ContextoProcesamiento CrearContextoMinimo()
    {
        var idCompania = Guid.NewGuid();
        var job = new BulkLoadJob
        {
            Id = Guid.NewGuid().ToString(),
            IdCompania = idCompania,
            Estado = EstadoBulkLoadJob.Procesando,
            Progreso = 0,
            TotalFilas = 1,
            FilasExitosas = 0,
            FilasConErrores = 0
        };
        var mockJobRepo = new Mock<IBulkLoadJobRepositorio>();
        mockJobRepo.Setup(r => r.ActualizarAsync(It.IsAny<BulkLoadJob>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var mockServiceBus = new Mock<IBulkLoadServiceBusService>();
        mockServiceBus.Setup(s => s.PublicarEventoProgresoAsync(It.IsAny<PublicarEventoProgresoRequest>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var mockMapper = new Mock<IBulkLoadMapperService>();
        var mockCrearUsuario = new Mock<ICrearUsuarioCasoDeUso>();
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

    [Fact]
    public void SetNext_ConHandler_DeberiaRetornarElMismoHandlerParaEncadenar()
    {
        var handler1 = new HandlerPruebaExitoso();
        var handler2 = new HandlerPruebaExitoso();

        var siguiente = handler1.SetNext(handler2);

        Assert.Same(handler2, siguiente);
    }

    [Fact]
    public async Task ProcesarAsync_CuandoProcesamientoExitosoSinSiguiente_DeberiaRetornarResultadoExitoso()
    {
        var handler = new HandlerPruebaExitoso();
        var contexto = CrearContextoMinimo();
        var filas = new List<FilaCargaMasivaDto> { CrearFila(1, "a@b.com") };

        var resultado = await handler.ProcesarAsync(filas, contexto, CancellationToken.None);

        Assert.True(resultado.Exitoso);
        Assert.Empty(resultado.Errores);
        Assert.Equal("OK", resultado.Mensaje);
    }

    [Fact]
    public async Task ProcesarAsync_CuandoProcesamientoFalla_NoDeberiaInvocarSiguienteHandler()
    {
        var handlerFallido = new HandlerPruebaFallido();
        var handlerSiguiente = new HandlerPruebaExitoso();
        handlerFallido.SetNext(handlerSiguiente);
        var contexto = CrearContextoMinimo();
        var filas = new List<FilaCargaMasivaDto> { CrearFila(1, "a@b.com") };

        var resultado = await handlerFallido.ProcesarAsync(filas, contexto, CancellationToken.None);

        Assert.False(resultado.Exitoso);
        Assert.Single(resultado.Errores);
        Assert.Equal("Fallido", resultado.Mensaje);
    }

    [Fact]
    public async Task ProcesarAsync_CuandoProcesamientoExitosoYSiguienteExiste_DeberiaInvocarSiguienteHandler()
    {
        var handler1 = new HandlerPruebaExitoso();
        var handler2 = new HandlerPruebaExitoso();
        handler1.SetNext(handler2);
        var contexto = CrearContextoMinimo();
        var filas = new List<FilaCargaMasivaDto> { CrearFila(1, "a@b.com") };

        var resultado = await handler1.ProcesarAsync(filas, contexto, CancellationToken.None);

        Assert.True(resultado.Exitoso);
        Assert.Equal("OK", resultado.Mensaje);
    }

    [Fact]
    public async Task ProcesarAsync_CuandoSegundoHandlerFalla_DeberiaRetornarResultadoFallidoDelSegundo()
    {
        var handler1 = new HandlerPruebaExitoso();
        var handler2 = new HandlerPruebaFallido(new List<ErrorValidacionDto> { new ErrorValidacionDto(2, "X", "Error segundo") });
        handler1.SetNext(handler2);
        var contexto = CrearContextoMinimo();
        var filas = new List<FilaCargaMasivaDto> { CrearFila(1, "a@b.com") };

        var resultado = await handler1.ProcesarAsync(filas, contexto, CancellationToken.None);

        Assert.False(resultado.Exitoso);
        Assert.Single(resultado.Errores);
        Assert.Equal(2, resultado.Errores[0].Fila);
        Assert.Equal("Error segundo", resultado.Errores[0].Mensaje);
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
}
