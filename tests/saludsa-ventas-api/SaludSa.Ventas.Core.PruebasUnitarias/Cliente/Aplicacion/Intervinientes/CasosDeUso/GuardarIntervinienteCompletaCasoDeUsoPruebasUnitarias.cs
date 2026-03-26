using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Shared.Aplicacion.UnidadTrabajo;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Cliente.Aplicacion.Intervinientes.CasosDeUso;

/// <summary>
/// Pruebas unitarias para GuardarIntervinienteCompletaCasoDeUso.
/// Caso de uso complejo con transacciones EF Core, validaciones y gRPC.
/// </summary>
public class GuardarIntervinienteCompletaCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IVentasUnidadTrabajo> _mockUnidadTrabajo;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<ISeguridadGrpcClient> _mockSeguridadGrpc;

    public GuardarIntervinienteCompletaCasoDeUsoPruebasUnitarias()
    {
        _mockUnidadTrabajo = new Mock<IVentasUnidadTrabajo>();
        _mockLogger = new Mock<ILoggerPort>();
        _mockSeguridadGrpc = new Mock<ISeguridadGrpcClient>();
    }

    [Fact]
    public void Constructor_ConUnidadTrabajoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new GuardarIntervinienteCompletaCasoDeUso(null!, _mockLogger.Object, _mockSeguridadGrpc.Object));
        Assert.Equal("unidadTrabajo", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new GuardarIntervinienteCompletaCasoDeUso(_mockUnidadTrabajo.Object, null!, _mockSeguridadGrpc.Object));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConSeguridadGrpcNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new GuardarIntervinienteCompletaCasoDeUso(_mockUnidadTrabajo.Object, _mockLogger.Object, null!));
        Assert.Equal("seguridadGrpcClient", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdCompaniaVacio_DeberiaRetornarFallo()
    {
        var casoDeUso = new GuardarIntervinienteCompletaCasoDeUso(
            _mockUnidadTrabajo.Object, _mockLogger.Object, _mockSeguridadGrpc.Object);

        var request = new SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes.GuardarIntervinienteCompletaRequest(
            IdIntervinientes: null,
            IdCompania: Guid.Empty,
            IdCatTipoIdentificacion: "CEDULA",
            NumeroIdentificacion: "1234567890",
            Nombres: "Juan",
            Apellidos: "Pérez",
            IdCatProvincia: "PICHINCHA",
            IdCatCiudad: "QUITO",
            Direccion: "Dirección de prueba",
            CorreoElectronico: "juan@test.com");

        var resultado = await casoDeUso.EjecutarAsync(request, Guid.Empty, "test");

        Assert.True(resultado.EsFallido);
    }

    [Fact]
    public async Task EjecutarAsync_SinCorreoElectronico_DeberiaRetornarFallo()
    {
        var request = new SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes.GuardarIntervinienteCompletaRequest(
            IdIntervinientes: null,
            IdCompania: Guid.NewGuid(),
            IdCatTipoIdentificacion: "CEDULA",
            NumeroIdentificacion: "1234567890",
            Nombres: "Juan",
            Apellidos: "Pérez",
            IdCatProvincia: "PICHINCHA",
            IdCatCiudad: "QUITO",
            Direccion: "Calle 1",
            CorreoElectronico: "");

        var casoDeUso = new GuardarIntervinienteCompletaCasoDeUso(
            _mockUnidadTrabajo.Object, _mockLogger.Object, _mockSeguridadGrpc.Object);

        var resultado = await casoDeUso.EjecutarAsync(request, request.IdCompania, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("correo", resultado.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_SinNumeroIdentificacionNiRazonSocial_DeberiaRetornarFallo()
    {
        var request = new SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes.GuardarIntervinienteCompletaRequest(
            IdIntervinientes: null,
            IdCompania: Guid.NewGuid(),
            IdCatTipoIdentificacion: "CEDULA",
            NumeroIdentificacion: null,
            Nombres: "Juan",
            Apellidos: "Pérez",
            IdCatProvincia: "PICHINCHA",
            IdCatCiudad: "QUITO",
            Direccion: "Calle 1",
            RazonSocial: null,
            CorreoElectronico: "juan@test.com");

        var casoDeUso = new GuardarIntervinienteCompletaCasoDeUso(
            _mockUnidadTrabajo.Object, _mockLogger.Object, _mockSeguridadGrpc.Object);

        var resultado = await casoDeUso.EjecutarAsync(request, request.IdCompania, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("identificación", resultado.Error, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Cuando ocurre una excepción dentro de la transacción (ej. SaveChangesAsync falla), se hace rollback y se retorna Resultado fallido.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_CuandoTransaccionLanzaExcepcion_DeberiaRetornarFalloYRegistrarError()
    {
        var options = new DbContextOptionsBuilder<VentasDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        await using var ctx = new VentasDbContextQueLanzaEnSaveChanges(options);
        var idCompania = Guid.NewGuid();
        var datos = new DatosInterviniente(
            IdCompania: idCompania,
            IdCatTipoIdentificacion: "CED",
            NumeroIdentificacion: "1234567890",
            Nombres: "Juan",
            Apellidos: "Pérez",
            IdCatProvincia: "P",
            IdCatCiudad: "Q",
            Direccion: "Calle 1",
            CorreoElectronico: "juan@test.com");
        var interviniente = new Interviniente(datos, "test");
        ctx.Intervinientes.Add(interviniente);
        await ctx.SaveChangesAsync();

        var logger = new Mock<ILoggerPort>();
        var casoDeUso = new GuardarIntervinienteCompletaCasoDeUso(ctx, logger.Object, _mockSeguridadGrpc.Object);
        var request = new SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes.GuardarIntervinienteCompletaRequest(
            IdIntervinientes: interviniente.IdIntervinientes,
            IdCompania: idCompania,
            IdCatTipoIdentificacion: "CED",
            NumeroIdentificacion: "1234567890",
            Nombres: "Juan",
            Apellidos: "Pérez",
            IdCatProvincia: "P",
            IdCatCiudad: "Q",
            Direccion: "Calle 1",
            CorreoElectronico: "juan@test.com");

        var resultado = await casoDeUso.EjecutarAsync(request, idCompania, "test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error al guardar interviniente completo", resultado.Error, StringComparison.OrdinalIgnoreCase);
        logger.Verify(
            x => x.Error(It.Is<string>(s => s.Contains("GuardarIntervinienteCompleta")), It.IsAny<Exception>(), It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    /// <summary>
    /// Contexto de prueba que lanza al llamar SaveChangesAsync para simular fallo de persistencia.
    /// Sobrescribe BeginTransactionAsync para devolver una transacción ficticia y evitar el error
    /// del proveedor in-memory (transacciones no soportadas).
    /// </summary>
    private sealed class VentasDbContextQueLanzaEnSaveChanges : VentasDbContext
    {
        private bool _primeraLlamada = true;

        public VentasDbContextQueLanzaEnSaveChanges(DbContextOptions<VentasDbContext> options)
            : base(options)
        {
        }

        public override Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IDbContextTransaction>(new TransaccionFicticia());
        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            if (_primeraLlamada)
            {
                _primeraLlamada = false;
                return base.SaveChangesAsync(cancellationToken);
            }

            throw new InvalidOperationException("Simulación de fallo en SaveChangesAsync");
        }
    }

    /// <summary>
    /// Transacción ficticia para pruebas: no-op para no usar el proveedor in-memory en BeginTransaction.
    /// </summary>
    private sealed class TransaccionFicticia : IDbContextTransaction
    {
        public Guid TransactionId => Guid.NewGuid();

        public void Commit() { }

        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public void Rollback() { }

        public Task RollbackAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public void Dispose() { }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
