using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes.CasosDeUso;
using SaludSa.Ventas.Core.Shared.Aplicacion.UnidadTrabajo;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Cliente.Aplicacion.Intervinientes.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ActualizarIntervinienteCompletaCasoDeUso"/>.
/// </summary>
public class ActualizarIntervinienteCompletaCasoDeUsoPruebasUnitarias
{
    [Fact]
    public void Constructor_ConUnidadTrabajoNull_DeberiaLanzarArgumentNullException()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var mockGrpc = new Mock<ISeguridadGrpcClient>();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarIntervinienteCompletaCasoDeUso(null!, mockLogger.Object, mockGrpc.Object));
        Assert.Equal("unidadTrabajo", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var mockUnidad = new Mock<IVentasUnidadTrabajo>();
        var mockGrpc = new Mock<ISeguridadGrpcClient>();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarIntervinienteCompletaCasoDeUso(mockUnidad.Object, null!, mockGrpc.Object));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConSeguridadGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var mockUnidad = new Mock<IVentasUnidadTrabajo>();
        var mockLogger = new Mock<ILoggerPort>();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarIntervinienteCompletaCasoDeUso(mockUnidad.Object, mockLogger.Object, null!));
        Assert.Equal("seguridadGrpcClient", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdCompaniaVacio_DeberiaRetornarFallo()
    {
        var mockUnidad = new Mock<IVentasUnidadTrabajo>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockGrpc = new Mock<ISeguridadGrpcClient>();
        var casoDeUso = new ActualizarIntervinienteCompletaCasoDeUso(
            mockUnidad.Object,
            mockLogger.Object,
            mockGrpc.Object);

        var request = new ActualizarIntervinienteCompletaRequest
        {
            IdIntervinientes = Guid.NewGuid(),
            IdCompania = Guid.Empty
        };

        var resultado = await casoDeUso.EjecutarAsync(
            request,
            Guid.Empty,
            "usuario",
            CancellationToken.None);

        Assert.True(resultado.EsFallido);
        Assert.True(resultado.Errores.Count > 0);
        Assert.Contains(resultado.Errores, e => e.Contains("IdCompania") && e.Contains("requerido"));
    }
}
