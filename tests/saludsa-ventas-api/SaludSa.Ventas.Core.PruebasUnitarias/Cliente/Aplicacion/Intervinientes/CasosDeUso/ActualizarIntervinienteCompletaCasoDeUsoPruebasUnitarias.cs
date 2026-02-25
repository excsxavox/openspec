using Microsoft.EntityFrameworkCore;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes.CasosDeUso;
using SaludSa.Ventas.Core.Shared.Aplicacion.UnidadTrabajo;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Cliente.Aplicacion.Intervinientes.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ActualizarIntervinienteCompletaCasoDeUso.
/// Caso de uso complejo con transacciones EF Core, validaciones y gRPC.
/// </summary>
public class ActualizarIntervinienteCompletaCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IVentasUnidadTrabajo> _mockUnidadTrabajo;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<ISeguridadGrpcClient> _mockSeguridadGrpc;

    public ActualizarIntervinienteCompletaCasoDeUsoPruebasUnitarias()
    {
        _mockUnidadTrabajo = new Mock<IVentasUnidadTrabajo>();
        _mockLogger = new Mock<ILoggerPort>();
        _mockSeguridadGrpc = new Mock<ISeguridadGrpcClient>();
    }

    [Fact]
    public void Constructor_ConUnidadTrabajoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarIntervinienteCompletaCasoDeUso(null!, _mockLogger.Object, _mockSeguridadGrpc.Object));
        Assert.Equal("unidadTrabajo", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarIntervinienteCompletaCasoDeUso(_mockUnidadTrabajo.Object, null!, _mockSeguridadGrpc.Object));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConSeguridadGrpcNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarIntervinienteCompletaCasoDeUso(_mockUnidadTrabajo.Object, _mockLogger.Object, null!));
        Assert.Equal("seguridadGrpcClient", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdCompaniaVacio_DeberiaRetornarFallo()
    {
        var casoDeUso = new ActualizarIntervinienteCompletaCasoDeUso(
            _mockUnidadTrabajo.Object, _mockLogger.Object, _mockSeguridadGrpc.Object);

        var request = new SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes.ActualizarIntervinienteCompletaRequest
        {
            IdIntervinientes = Guid.NewGuid()
        };

        var resultado = await casoDeUso.EjecutarAsync(request, Guid.Empty, "test");

        Assert.True(resultado.EsFallido);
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
