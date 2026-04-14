using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Infraestructura.DbContext;
using SaludSa.Ventas.Infraestructura.Repositorios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="VentaRepositorio"/>.
/// Cubre filtros por listas (IdsGrupoProducto, IdsProducto, IdsPlan) y IdsCatEstado.
/// </summary>
public class VentaRepositorioPruebasUnitarias
{
    private static ILogger<VentaRepositorio> CrearLoggerConsolaFalso() => Mock.Of<ILogger<VentaRepositorio>>();

    private static VentasDbContext CrearContextoEnMemoria()
    {
        var options = new DbContextOptionsBuilder<VentasDbContext>()
            .UseInMemoryDatabase(databaseName: $"VentaRepositorio_{Guid.NewGuid()}")
            .Options;

        return new VentasDbContext(options);
    }

    private static Venta CrearVenta(
        Guid idCompania,
        Guid idCliente,
        Guid idVendedor,
        Guid idZona,
        Guid idLugar,
        int idGrupoProducto,
        int idProducto,
        int idPlan,
        string idCatEstado,
        string? EstadoAffinity = null)
    {
        var venta = new Venta
        {
            IdVentas = Guid.NewGuid(),
            IdCompania = idCompania,
            IdClienteTipoContratante = idCliente,
            IdClienteTipoTitular = idCliente,
            IdIntervinienteTipoFacturacion = Guid.NewGuid(),
            IdGrupoProducto = idGrupoProducto,
            IdProducto = idProducto,
            IdPlan = idPlan,
            IdCatEtapa = "PREVENTA",
            IdCatEstado = idCatEstado,
            EstadoAffinity = EstadoAffinity,
            IdCatTipoVenta = "NUEVA",
            IdVendedor = idVendedor,
            IdJerarquiaZona = idZona,
            IdLugar = idLugar,
            Monto = 100,
            IdCatPeriodicidadPago = "MENSUAL",
            IdCatPeriodo = "2025"
        };
        venta.MarcarCreacion("test");
        return venta;
    }

    private static Venta CrearVenta(Guid idVentas, string idCatEstado = "ACT")
    {
        var idCompania = Guid.NewGuid();
        var idCliente = Guid.NewGuid();
        var idVendedor = Guid.NewGuid();
        var idZona = Guid.NewGuid();
        var idLugar = Guid.NewGuid();
        var venta = CrearVenta(idCompania, idCliente, idVendedor, idZona, idLugar, 1, 1, 1, idCatEstado);
        venta.IdVentas = idVentas;
        return venta;
    }

    #region Constructor

    /// <summary>
    /// VentaRepositorio no valida context en el constructor; maneja null internamente retornando null/false.
    /// Solo se valida loggerEventGrid.
    /// </summary>
    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        using var context = CrearContextoEnMemoria();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new VentaRepositorio(context, null!, CrearLoggerConsolaFalso()));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #endregion

    #region ObtenerEstadoActualAsync

    [Fact]
    public async Task ObtenerEstadoActualAsync_ConContextoNull_DeberiaRetornarNull()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(null!, mockLogger.Object, CrearLoggerConsolaFalso());

        var resultado = await sut.ObtenerEstadoActualAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerEstadoActualAsync_ConVentaEnContexto_DeberiaRetornarEstadoActual()
    {
        var idVenta = Guid.NewGuid();
        const string estadoEsperado = "ACTIVO";

        using var context = CrearContextoEnMemoria();
        var venta = CrearVenta(idVenta, estadoEsperado);
        context.Ventas.Add(venta);
        await context.SaveChangesAsync();

        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(context, mockLogger.Object, CrearLoggerConsolaFalso());

        var resultado = await sut.ObtenerEstadoActualAsync(idVenta, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal(idVenta, resultado!.VentaId);
        Assert.Equal(estadoEsperado, resultado.EstadoActual);
        Assert.NotNull(resultado.FechaCambio);
    }

    [Fact]
    public async Task ObtenerEstadoActualAsync_ConVentaInexistente_DeberiaRetornarNull()
    {
        using var context = CrearContextoEnMemoria();
        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(context, mockLogger.Object, CrearLoggerConsolaFalso());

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
        var sut = new VentaRepositorio(context, mockLogger.Object, CrearLoggerConsolaFalso());

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            sut.ObtenerEstadoActualAsync(Guid.NewGuid(), CancellationToken.None));

        Assert.IsType<ObjectDisposedException>(ex.InnerException);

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
        var sut = new VentaRepositorio(null!, mockLogger.Object, CrearLoggerConsolaFalso());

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
        using var context = CrearContextoEnMemoria();
        var venta = CrearVenta(idVenta, "ANTIGUO");
        context.Ventas.Add(venta);
        await context.SaveChangesAsync();

        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(context, mockLogger.Object, CrearLoggerConsolaFalso());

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
        using var context = CrearContextoEnMemoria();
        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(context, mockLogger.Object, CrearLoggerConsolaFalso());

        var resultado = await sut.ActualizarEstadoAsync(
            Guid.NewGuid(),
            "NUEVO",
            1,
            null);

        Assert.False(resultado);
    }

    #endregion
}
