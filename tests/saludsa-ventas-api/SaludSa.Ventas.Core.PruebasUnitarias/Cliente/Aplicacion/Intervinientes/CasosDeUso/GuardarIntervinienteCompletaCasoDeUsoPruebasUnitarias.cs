using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes.CasosDeUso;
using SaludSa.Ventas.Core.Shared.Aplicacion.UnidadTrabajo;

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

}
