using Microsoft.EntityFrameworkCore;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Infraestructura.DbContext;
using SaludSa.Ventas.Infraestructura.Repositorios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="VentaRepositorio"/>.
/// </summary>
public class VentaRepositorioPruebasUnitarias
{
    private static VentasDbContext CrearContextoInMemory()
    {
        var options = new DbContextOptionsBuilder<VentasDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new VentasDbContext(options);
    }

    private static Venta CrearVenta(Guid idVentas, string idCatEstado = "ACT")
    {
        var venta = new Venta
        {
            IdVentas = idVentas,
            IdCompania = Guid.NewGuid(),
            IdClienteTipoContratante = Guid.NewGuid(),
            IdClienteTipoTitular = Guid.NewGuid(),
            IdIntervinienteTipoFacturacion = Guid.NewGuid(),
            IdGrupoProducto = 1,
            IdProducto = 1,
            IdPlan = 1,
            IdCatPeriodicidadPago = "MEN",
            Monto = 100m,
            IdCatEtapa = "ETAPA",
            IdCatEstado = idCatEstado,
            IdCatTipoVenta = "NORMAL",
            IdVendedor = Guid.NewGuid(),
            IdJerarquiaZona = Guid.NewGuid(),
            IdLugar = Guid.NewGuid(),
            IdCatPeriodo = "2024"
        };
        venta.MarcarCreacion("test");
        return venta;
    }

    #region Constructor

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        using var contexto = CrearContextoInMemory();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new VentaRepositorio(contexto, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #endregion

    #region ObtenerEstadoActualAsync

    [Fact]
    public async Task ObtenerEstadoActualAsync_ConContextoNull_DeberiaRetornarNull()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(null!, mockLogger.Object);

        var resultado = await sut.ObtenerEstadoActualAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerEstadoActualAsync_ConVentaEnContexto_DeberiaRetornarEstadoActual()
    {
        var idVenta = Guid.NewGuid();
        const string estadoEsperado = "ACTIVO";

        using var contexto = CrearContextoInMemory();
        var venta = CrearVenta(idVenta, estadoEsperado);
        contexto.Ventas.Add(venta);
        await contexto.SaveChangesAsync();

        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(contexto, mockLogger.Object);

        var resultado = await sut.ObtenerEstadoActualAsync(idVenta, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal(idVenta, resultado!.VentaId);
        Assert.Equal(estadoEsperado, resultado.EstadoActual);
        Assert.NotNull(resultado.FechaCambio);
    }

    [Fact]
    public async Task ObtenerEstadoActualAsync_ConVentaInexistente_DeberiaRetornarNull()
    {
        using var contexto = CrearContextoInMemory();
        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(contexto, mockLogger.Object);

        var resultado = await sut.ObtenerEstadoActualAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerEstadoActualAsync_ConExcepcion_DeberiaRegistrarErrorYLanzar()
    {
        var options = new DbContextOptionsBuilder<VentasDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        var context = new VentasDbContext(options);
        await context.DisposeAsync();

        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(context, mockLogger.Object);

        await Assert.ThrowsAsync<ObjectDisposedException>(() =>
            sut.ObtenerEstadoActualAsync(Guid.NewGuid(), CancellationToken.None));

        mockLogger.Verify(
            l => l.Error(
                "Error al consultar estado de venta",
                It.IsAny<Exception>(),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("VentaId") && d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    #endregion

    #region ActualizarEstadoAsync

    [Fact]
    public async Task ActualizarEstadoAsync_ConContextoNull_DeberiaRetornarFalse()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(null!, mockLogger.Object);

        var resultado = await sut.ActualizarEstadoAsync(
            Guid.NewGuid(),
            "NUEVO",
            1,
            null);

        Assert.False(resultado);
    }

    [Fact]
    public async Task ActualizarEstadoAsync_ConVentaEnContexto_DeberiaActualizarYRetornarTrue()
    {
        var idVenta = Guid.NewGuid();
        using var contexto = CrearContextoInMemory();
        var venta = CrearVenta(idVenta, "ANTIGUO");
        contexto.Ventas.Add(venta);
        await contexto.SaveChangesAsync();

        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(contexto, mockLogger.Object);

        var resultado = await sut.ActualizarEstadoAsync(
            idVenta,
            "NUEVO_ESTADO",
            99,
            "obs");

        Assert.True(resultado);
        Assert.Equal("NUEVO_ESTADO", venta.IdCatEstado);
    }

    [Fact]
    public async Task ActualizarEstadoAsync_ConVentaInexistente_DeberiaRetornarFalse()
    {
        using var contexto = CrearContextoInMemory();
        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(contexto, mockLogger.Object);

        var resultado = await sut.ActualizarEstadoAsync(
            Guid.NewGuid(),
            "NUEVO",
            1,
            null);

        Assert.False(resultado);
    }

    #endregion
}
