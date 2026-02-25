using Microsoft.EntityFrameworkCore;
using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes.CasosDeUso;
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
        var options = new DbContextOptionsBuilder<VentasDbContext>()
            .UseInMemoryDatabase("ActualizarInterviniente_" + Guid.NewGuid().ToString("N"))
            .ConfigureWarnings(w => w.Ignore(new Microsoft.Extensions.Logging.EventId(30000, "TransactionIgnoredWarning")))
            .Options;
        await using var context = new VentasDbContext(options);

        var casoDeUso = new ActualizarIntervinienteCompletaCasoDeUso(
            context, _mockLogger.Object, _mockSeguridadGrpc.Object);

        var request = new SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes.ActualizarIntervinienteCompletaRequest
        {
            IdIntervinientes = idIntervinienteInexistente,
            IdCompania = Guid.Empty
        };

        var resultado = await casoDeUso.EjecutarAsync(request, idCompania, "test", CancellationToken.None);

        Assert.True(resultado.EsFallido);
        Assert.Equal(idCompania, request.IdCompania);
        Assert.Contains(resultado.Errores, e => e.Contains("No se encontró el interviniente", StringComparison.OrdinalIgnoreCase));
    }
}
