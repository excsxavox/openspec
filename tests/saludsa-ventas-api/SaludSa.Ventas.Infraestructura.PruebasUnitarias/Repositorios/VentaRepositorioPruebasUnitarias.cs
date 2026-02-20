using Microsoft.EntityFrameworkCore;
using Moq;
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
    private static VentasDbContext CrearContextoEnMemoria()
    {
        var options = new DbContextOptionsBuilder<VentasDbContext>()
            .UseInMemoryDatabase(databaseName: $"VentaRepositorio_{Guid.NewGuid()}")
            .Options;

        return new VentasDbContext(options);
    }

    private static async Task<VentasDbContext> CrearContextoConDatosAsync()
    {
        var context = CrearContextoEnMemoria();
        var idCompania = Guid.NewGuid();
        var idCliente1 = Guid.NewGuid();
        var idCliente2 = Guid.NewGuid();
        var idVendedor = Guid.NewGuid();
        var idZona = Guid.NewGuid();
        var idLugar = Guid.NewGuid();

        var ventas = new[]
        {
            CrearVenta(idCompania, idCliente1, idVendedor, idZona, idLugar, 10, 100, 1000, "VIGENTE"),
            CrearVenta(idCompania, idCliente1, idVendedor, idZona, idLugar, 20, 200, 2000, "CANCELADO"),
            CrearVenta(idCompania, idCliente2, idVendedor, idZona, idLugar, 10, 101, 1001, "VIGENTE"),
            CrearVenta(idCompania, idCliente2, idVendedor, idZona, idLugar, 30, 300, 3000, "ANULADO"),
        };

        await context.Ventas.AddRangeAsync(ventas);
        await context.SaveChangesAsync();
        return context;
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
        string idCatEstado)
    {
        return new Venta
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
            IdCatTipoVenta = "NUEVA",
            IdVendedor = idVendedor,
            IdJerarquiaZona = idZona,
            IdLugar = idLugar,
            Monto = 100,
            IdCatPeriodicidadPago = "MENSUAL",
            IdCatPeriodo = "2025",
            FechaCreacion = DateTime.UtcNow.AddDays(-1),
            FechaModificacion = DateTime.UtcNow
        };
    }

    #region Constructor

    [Fact]
    public void Constructor_ConContextNull_DeberiaLanzarArgumentNullException()
    {
        var mockLogger = new Mock<ILoggerPort>();
        using var context = CrearContextoEnMemoria();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new VentaRepositorio(null!, mockLogger.Object));

        Assert.Equal("context", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        using var context = CrearContextoEnMemoria();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new VentaRepositorio(context, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #endregion

    #region ConsultarAsync - Filtros por listas

    [Fact]
    public async Task ConsultarAsync_ConIdsGrupoProducto_DeberiaFiltrarCorrectamente()
    {
        await using var context = await CrearContextoConDatosAsync();
        var mockLogger = new Mock<ILoggerPort>();
        var repositorio = new VentaRepositorio(context, mockLogger.Object);

        var filtros = new ConsultarVentasFiltros(
            IdCompania: context.Ventas.First().IdCompania,
            IdsGrupoProducto: new[] { 10, 30 });

        var (datos, total) = await repositorio.ConsultarAsync(filtros, 1, 10);

        Assert.Equal(3, total);
        Assert.All(datos, v => Assert.Contains(v.IdGrupoProducto, new[] { 10, 30 }));
    }

    [Fact]
    public async Task ConsultarAsync_ConIdsProducto_DeberiaFiltrarCorrectamente()
    {
        await using var context = await CrearContextoConDatosAsync();
        var mockLogger = new Mock<ILoggerPort>();
        var repositorio = new VentaRepositorio(context, mockLogger.Object);

        var filtros = new ConsultarVentasFiltros(
            IdCompania: context.Ventas.First().IdCompania,
            IdsProducto: new[] { 100, 300 });

        var (datos, total) = await repositorio.ConsultarAsync(filtros, 1, 10);

        Assert.Equal(2, total);
        Assert.All(datos, v => Assert.Contains(v.IdProducto, new[] { 100, 300 }));
    }

    [Fact]
    public async Task ConsultarAsync_ConIdsPlan_DeberiaFiltrarCorrectamente()
    {
        await using var context = await CrearContextoConDatosAsync();
        var mockLogger = new Mock<ILoggerPort>();
        var repositorio = new VentaRepositorio(context, mockLogger.Object);

        var filtros = new ConsultarVentasFiltros(
            IdCompania: context.Ventas.First().IdCompania,
            IdsPlan: new[] { 1000, 3000 });

        var (datos, total) = await repositorio.ConsultarAsync(filtros, 1, 10);

        Assert.Equal(2, total);
        Assert.All(datos, v => Assert.Contains(v.IdPlan, new[] { 1000, 3000 }));
    }

    [Fact]
    public async Task ConsultarAsync_ConIdsCatEstado_DeberiaFiltrarCorrectamente()
    {
        await using var context = await CrearContextoConDatosAsync();
        var mockLogger = new Mock<ILoggerPort>();
        var repositorio = new VentaRepositorio(context, mockLogger.Object);

        var filtros = new ConsultarVentasFiltros(
            IdCompania: context.Ventas.First().IdCompania,
            IdsCatEstado: new[] { "VIGENTE", "CANCELADO" });

        var (datos, total) = await repositorio.ConsultarAsync(filtros, 1, 10);

        Assert.Equal(3, total);
        Assert.All(datos, v => Assert.Contains(v.IdCatEstado, new[] { "VIGENTE", "CANCELADO" }));
    }

    [Fact]
    public async Task ConsultarAsync_ConIdsGrupoProductoVacios_NoDeberiaAplicarFiltro()
    {
        await using var context = await CrearContextoConDatosAsync();
        var mockLogger = new Mock<ILoggerPort>();
        var repositorio = new VentaRepositorio(context, mockLogger.Object);

        var filtros = new ConsultarVentasFiltros(
            IdCompania: context.Ventas.First().IdCompania,
            IdsGrupoProducto: Array.Empty<int>());

        var (_, total) = await repositorio.ConsultarAsync(filtros, 1, 10);

        Assert.Equal(4, total);
    }

    #endregion

    #region ConsultarTodosAsync - Filtros por listas

    [Fact]
    public async Task ConsultarTodosAsync_ConIdsGrupoProducto_DeberiaFiltrarCorrectamente()
    {
        await using var context = await CrearContextoConDatosAsync();
        var mockLogger = new Mock<ILoggerPort>();
        var repositorio = new VentaRepositorio(context, mockLogger.Object);

        var filtros = new ConsultarVentasFiltros(
            IdCompania: context.Ventas.First().IdCompania,
            IdsGrupoProducto: new[] { 10 });

        var datos = await repositorio.ConsultarTodosAsync(filtros);

        Assert.Equal(2, datos.Count);
        Assert.All(datos, v => Assert.Equal(10, v.IdGrupoProducto));
    }

    [Fact]
    public async Task ConsultarTodosAsync_ConIdsCatEstado_DeberiaFiltrarCorrectamente()
    {
        await using var context = await CrearContextoConDatosAsync();
        var mockLogger = new Mock<ILoggerPort>();
        var repositorio = new VentaRepositorio(context, mockLogger.Object);

        var filtros = new ConsultarVentasFiltros(
            IdCompania: context.Ventas.First().IdCompania,
            IdsCatEstado: new[] { "VIGENTE" });

        var datos = await repositorio.ConsultarTodosAsync(filtros);

        Assert.Equal(2, datos.Count);
        Assert.All(datos, v => Assert.Equal("VIGENTE", v.IdCatEstado));
    }

    #endregion

    #region Filtros individuales (IdGrupoProducto, IdProducto, IdPlan)

    [Fact]
    public async Task ConsultarAsync_ConIdGrupoProductoIndividual_DeberiaFiltrarCorrectamente()
    {
        await using var context = await CrearContextoConDatosAsync();
        var mockLogger = new Mock<ILoggerPort>();
        var repositorio = new VentaRepositorio(context, mockLogger.Object);

        var filtros = new ConsultarVentasFiltros(
            IdCompania: context.Ventas.First().IdCompania,
            IdGrupoProducto: 20);

        var (datos, total) = await repositorio.ConsultarAsync(filtros, 1, 10);

        Assert.Equal(1, total);
        Assert.Equal(20, datos[0].IdGrupoProducto);
    }

    #endregion
}
