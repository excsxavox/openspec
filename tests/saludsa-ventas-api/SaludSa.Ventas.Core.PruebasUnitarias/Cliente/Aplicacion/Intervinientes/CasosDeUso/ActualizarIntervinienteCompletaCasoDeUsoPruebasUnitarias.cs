using Microsoft.EntityFrameworkCore;
using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Shared.Aplicacion.UnidadTrabajo;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Cliente.Aplicacion.Intervinientes.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ActualizarIntervinienteCompletaCasoDeUso"/>.
/// </summary>
public class ActualizarIntervinienteCompletaCasoDeUsoPruebasUnitarias
{
    [Fact]
    public void Constructor_ConUnidadTrabajoNull_DeberiaLanzarArgumentNullException()
    {
        var logger = new Mock<ILoggerPort>().Object;
        var seguridadGrpc = new Mock<ISeguridadGrpcClient>().Object;

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarIntervinienteCompletaCasoDeUso(null!, logger, seguridadGrpc));

        Assert.Equal("unidadTrabajo", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var unidadTrabajo = new Mock<IVentasUnidadTrabajo>().Object;
        var seguridadGrpc = new Mock<ISeguridadGrpcClient>().Object;

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarIntervinienteCompletaCasoDeUso(unidadTrabajo, null!, seguridadGrpc));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConSeguridadGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var unidadTrabajo = new Mock<IVentasUnidadTrabajo>().Object;
        var logger = new Mock<ILoggerPort>().Object;

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarIntervinienteCompletaCasoDeUso(unidadTrabajo, logger, null!));

        Assert.Equal("seguridadGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarse()
    {
        var unidadTrabajo = new Mock<IVentasUnidadTrabajo>().Object;
        var logger = new Mock<ILoggerPort>().Object;
        var seguridadGrpc = new Mock<ISeguridadGrpcClient>().Object;

        var casoDeUso = new ActualizarIntervinienteCompletaCasoDeUso(unidadTrabajo, logger, seguridadGrpc);

        Assert.NotNull(casoDeUso);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdCompaniaVacio_DeberiaRetornarFallo()
    {
        var unidadTrabajo = new Mock<IVentasUnidadTrabajo>().Object;
        var logger = new Mock<ILoggerPort>().Object;
        var seguridadGrpc = new Mock<ISeguridadGrpcClient>().Object;
        var casoDeUso = new ActualizarIntervinienteCompletaCasoDeUso(unidadTrabajo, logger, seguridadGrpc);

        var request = new ActualizarIntervinienteCompletaRequest
        {
            IdIntervinientes = Guid.NewGuid(),
            IdCompania = Guid.Empty
        };

        var resultado = await casoDeUso.EjecutarAsync(
            request,
            idCompania: Guid.Empty,
            usuarioAuditoria: "test",
            CancellationToken.None);

        Assert.True(resultado.EsFallido);
        Assert.Contains("IdCompania", resultado.Error, StringComparison.OrdinalIgnoreCase);
    }

    private static VentasDbContext CrearContextoInMemory()
    {
        var opciones = new DbContextOptionsBuilder<VentasDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(new Microsoft.Extensions.Logging.EventId(30000, "TransactionIgnoredWarning")))
            .Options;
        return new VentasDbContext(opciones);
    }

    [Fact]
    public async Task EjecutarAsync_ConIntervinienteNoEncontrado_DeberiaRetornarFallo()
    {
        await using var ctx = CrearContextoInMemory();
        var logger = new Mock<ILoggerPort>().Object;
        var seguridadGrpc = new Mock<ISeguridadGrpcClient>().Object;
        var casoDeUso = new ActualizarIntervinienteCompletaCasoDeUso(ctx, logger, seguridadGrpc);

        var idCompania = Guid.NewGuid();
        var request = new ActualizarIntervinienteCompletaRequest
        {
            IdIntervinientes = Guid.NewGuid(),
            IdCompania = idCompania
        };

        var resultado = await casoDeUso.EjecutarAsync(
            request,
            idCompania,
            "test",
            CancellationToken.None);

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se encontró el interviniente", resultado.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdCompaniaEnRequestVacio_DeberiaAsignarIdCompaniaAlRequest()
    {
        await using var ctx = CrearContextoInMemory();
        var logger = new Mock<ILoggerPort>().Object;
        var seguridadGrpc = new Mock<ISeguridadGrpcClient>().Object;
        var casoDeUso = new ActualizarIntervinienteCompletaCasoDeUso(ctx, logger, seguridadGrpc);

        var idCompania = Guid.NewGuid();
        var request = new ActualizarIntervinienteCompletaRequest
        {
            IdIntervinientes = Guid.NewGuid(),
            IdCompania = Guid.Empty
        };

        var resultado = await casoDeUso.EjecutarAsync(request, idCompania, "test", CancellationToken.None);

        Assert.True(resultado.EsFallido);
        Assert.Equal(idCompania, request.IdCompania);
    }

    [Fact]
    public async Task EjecutarAsync_ConRequestIdCompaniaDiferente_AsignaIdCompaniaYRetornaFalloSiIntervinienteNoExiste()
    {
        var idCompania = Guid.NewGuid();
        var idIntervinienteInexistente = Guid.NewGuid();
        await using var context = CrearContextoInMemory();
        var logger = new Mock<ILoggerPort>().Object;
        var seguridadGrpc = new Mock<ISeguridadGrpcClient>().Object;

        var casoDeUso = new ActualizarIntervinienteCompletaCasoDeUso(
            context, logger, seguridadGrpc);

        var request = new SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes.ActualizarIntervinienteCompletaRequest
        {
            IdIntervinientes = idIntervinienteInexistente,
            IdCompania = Guid.Empty
        };

        var resultado = await casoDeUso.EjecutarAsync(request, idCompania, "test", CancellationToken.None);

        Assert.True(resultado.EsFallido);
        Assert.Equal(idCompania, request.IdCompania);
        Assert.Contains("No se encontró el interviniente", resultado.Error, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Cuando se actualiza el número de identificación a uno que ya tiene otro interviniente activo en la misma compañía,
    /// se lanza InvalidOperationException y el catch devuelve Resultado fallido con mensaje que incluye Inner cuando existe.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConNumeroIdentificacionDuplicadoEnMismaCompania_DeberiaRetornarFalloYRegistrarError()
    {
        await using var ctx = CrearContextoInMemory();
        var logger = new Mock<ILoggerPort>();
        var seguridadGrpc = new Mock<ISeguridadGrpcClient>().Object;
        var idCompania = Guid.NewGuid();

        var datos1 = new DatosInterviniente(
            IdCompania: idCompania,
            IdCatTipoIdentificacion: "CED",
            NumeroIdentificacion: "1111111111",
            Nombres: "Juan",
            Apellidos: "Pérez",
            IdCatProvincia: "P",
            IdCatCiudad: "Q",
            Direccion: "Calle 1",
            CorreoElectronico: "juan@test.com");
        var interviniente1 = new Interviniente(datos1, "test");
        var datos2 = new DatosInterviniente(
            IdCompania: idCompania,
            IdCatTipoIdentificacion: "CED",
            NumeroIdentificacion: "2222222222",
            Nombres: "María",
            Apellidos: "López",
            IdCatProvincia: "P",
            IdCatCiudad: "Q",
            Direccion: "Calle 2",
            CorreoElectronico: "maria@test.com");
        var interviniente2 = new Interviniente(datos2, "test");

        ctx.Intervinientes.Add(interviniente1);
        ctx.Intervinientes.Add(interviniente2);
        await ctx.SaveChangesAsync();

        var casoDeUso = new ActualizarIntervinienteCompletaCasoDeUso(ctx, logger.Object, seguridadGrpc);
        var request = new ActualizarIntervinienteCompletaRequest
        {
            IdIntervinientes = interviniente1.IdIntervinientes,
            IdCompania = idCompania,
            NumeroIdentificacion = "2222222222"
        };

        var resultado = await casoDeUso.EjecutarAsync(request, idCompania, "test", CancellationToken.None);

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error al actualizar interviniente", resultado.Error, StringComparison.OrdinalIgnoreCase);
        logger.Verify(
            x => x.Error(It.Is<string>(s => s.Contains("ActualizarIntervinienteCompleta")), It.IsAny<Exception>(), It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }
}
