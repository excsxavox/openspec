using SaludSa.Usuarios.Infraestructura.Servicios;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="BulkLoadServiceBusServiceNoOp"/>.
/// </summary>
public class BulkLoadServiceBusServiceNoOpPruebasUnitarias
{
    [Fact]
    public async Task EnviarJobParaProcesarAsync_DeberiaCompletarseSinEnviarMensajes()
    {
        var sut = new BulkLoadServiceBusServiceNoOp();

        var tarea = sut.EnviarJobParaProcesarAsync("job-test", CancellationToken.None);
        await tarea;

        Assert.True(tarea.IsCompletedSuccessfully);
    }

    [Fact]
    public async Task PublicarEventoProgresoAsync_DeberiaCompletarseSinEnviarMensajes()
    {
        var sut = new BulkLoadServiceBusServiceNoOp();
        var request = new PublicarEventoProgresoRequest(
            "job-1",
            "Procesando",
            50,
            100,
            40,
            10,
            "En curso",
            null);

        var tarea = sut.PublicarEventoProgresoAsync(request, CancellationToken.None);
        await tarea;

        Assert.True(tarea.IsCompletedSuccessfully);
    }

    [Fact]
    public async Task PublicarEventoFallidoAsync_SinListaErrores_DeberiaCompletarse()
    {
        var sut = new BulkLoadServiceBusServiceNoOp();

        var tarea = sut.PublicarEventoFallidoAsync("job-2", "Error de prueba", null, CancellationToken.None);
        await tarea;

        Assert.True(tarea.IsCompletedSuccessfully);
    }

    [Fact]
    public async Task PublicarEventoFallidoAsync_ConListaErrores_DeberiaCompletarse()
    {
        var sut = new BulkLoadServiceBusServiceNoOp();
        var errores = new List<ErrorValidacionDto>
        {
            new(1, "Campo", "Mensaje")
        };

        var tarea = sut.PublicarEventoFallidoAsync("job-3", "Falló", errores, CancellationToken.None);
        await tarea;

        Assert.True(tarea.IsCompletedSuccessfully);
    }

    [Fact]
    public async Task PublicarEventoCompletadoAsync_DeberiaCompletarse()
    {
        var sut = new BulkLoadServiceBusServiceNoOp();

        var tarea = sut.PublicarEventoCompletadoAsync("job-4", 100, 95, 5, CancellationToken.None);
        await tarea;

        Assert.True(tarea.IsCompletedSuccessfully);
    }
}
