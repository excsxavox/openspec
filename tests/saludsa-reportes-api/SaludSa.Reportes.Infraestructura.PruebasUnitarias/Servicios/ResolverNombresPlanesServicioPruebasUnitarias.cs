using Microsoft.EntityFrameworkCore;
using Moq;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Servicios;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;
 
namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Servicios;
 
/// <summary>
/// Pruebas unitarias para <see cref="ResolverNombresPlanesServicio"/>.
/// </summary>
public class ResolverNombresPlanesServicioPruebasUnitarias
{
    private static ILoggerPort CrearLoggerEventGrid()
    {
        return new Mock<ILoggerPort>().Object;
    }
 
    private static IFabricDbContextFactory<ReportesDbContext> CrearFactoryConInMemory()
    {
        var options = new DbContextOptionsBuilder<ReportesDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
 
        var mockFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        mockFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .Returns(async (CancellationToken _) =>
            {
                var context = new ReportesDbContext(options);
                await context.Database.EnsureCreatedAsync();
                return context;
            });
        return mockFactory.Object;
    }
 
    private static async Task<ReportesDbContext> CrearContextoConDatosAsync(
        List<CuotaCobrada>? cuotasCobradas = null,
        List<DimProducto>? dimProductos = null,
        List<MetricaVentaEjecutivo>? metricas = null)
    {
        var options = new DbContextOptionsBuilder<ReportesDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
 
        var context = new ReportesDbContext(options);
        await context.Database.EnsureCreatedAsync();
 
        if (cuotasCobradas != null)
        {
            await context.CuotasCobradas.AddRangeAsync(cuotasCobradas);
            await context.SaveChangesAsync();
        }
 
        if (dimProductos != null)
        {
            await context.DimProductos.AddRangeAsync(dimProductos);
            await context.SaveChangesAsync();
        }
 
        if (metricas != null)
        {
            await context.MetricasVentasEjecutivo.AddRangeAsync(metricas);
            await context.SaveChangesAsync();
        }
 
        return context;
    }
 
    private static IFabricDbContextFactory<ReportesDbContext> CrearFactoryConContexto(ReportesDbContext context)
    {
        var mockFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        mockFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(context);
        return mockFactory.Object;
    }
 
    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var logger = CrearLoggerEventGrid();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ResolverNombresPlanesServicio(null!, logger));
        Assert.Equal("dbContextFactory", ex.ParamName);
    }
 
    [Fact]
    public void Constructor_ConLoggerEventGridNull_DeberiaLanzarArgumentNullException()
    {
        var factory = CrearFactoryConInMemory();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ResolverNombresPlanesServicio(factory, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }
 
    [Fact]
    public async Task ResolverNombresPlanesAsync_ConNull_DeberiaRetornarNull()
    {
        var factory = CrearFactoryConInMemory();
        var servicio = new ResolverNombresPlanesServicio(factory, CrearLoggerEventGrid());
 
        var resultado = await servicio.ResolverNombresPlanesAsync(null);
 
        Assert.Null(resultado);
    }
 
    [Fact]
    public async Task ResolverNombresPlanesAsync_ConStringVacio_DeberiaRetornarVacio()
    {
        var factory = CrearFactoryConInMemory();
        var servicio = new ResolverNombresPlanesServicio(factory, CrearLoggerEventGrid());
 
        var resultado = await servicio.ResolverNombresPlanesAsync("");
 
        Assert.Equal("", resultado);
    }
 
    [Fact]
    public async Task ResolverNombresPlanesAsync_ConTodos_DeberiaRetornarTodos()
    {
        var factory = CrearFactoryConInMemory();
        var servicio = new ResolverNombresPlanesServicio(factory, CrearLoggerEventGrid());
 
        var resultado = await servicio.ResolverNombresPlanesAsync("Todos");
 
        Assert.Equal("Todos", resultado);
    }
 
    [Fact]
    public async Task ResolverNombresPlanesAsync_ConTodosConEspacios_DeberiaRetornarTodos()
    {
        var factory = CrearFactoryConInMemory();
        var servicio = new ResolverNombresPlanesServicio(factory, CrearLoggerEventGrid());
 
        var resultado = await servicio.ResolverNombresPlanesAsync("  Todos  ");
 
        Assert.Equal("  Todos  ", resultado);
    }
 
    [Fact]
    public async Task ResolverNombresPlanesAsync_ConNombresNoIds_DeberiaRetornarValorOriginal()
    {
        var factory = CrearFactoryConInMemory();
        var servicio = new ResolverNombresPlanesServicio(factory, CrearLoggerEventGrid());
 
        var resultado = await servicio.ResolverNombresPlanesAsync("Plan Básico, Plan Full");
 
        Assert.Equal("Plan Básico, Plan Full", resultado);
    }
 
    [Fact]
    public async Task ResolverNombresPlanesAsync_ConIdsInvalidos_DeberiaRetornarValorOriginal()
    {
        var factory = CrearFactoryConInMemory();
        var servicio = new ResolverNombresPlanesServicio(factory, CrearLoggerEventGrid());
 
        var resultado = await servicio.ResolverNombresPlanesAsync("abc,xyz");
 
        Assert.Equal("abc,xyz", resultado);
    }
 
    [Fact]
    public async Task ResolverNombresPlanesAsync_ConIdCero_DeberiaRetornarValorOriginal()
    {
        var factory = CrearFactoryConInMemory();
        var servicio = new ResolverNombresPlanesServicio(factory, CrearLoggerEventGrid());
 
        var resultado = await servicio.ResolverNombresPlanesAsync("1,0,2");
 
        Assert.Equal("1,0,2", resultado);
    }
 
    [Fact]
    public async Task ResolverNombresPlanesAsync_ConCuotasCobradas_DeberiaResolverNombres()
    {
        var cuotas = new List<CuotaCobrada>
        {
            new() { IdPlanProducto = 10, Plan = "Plan Cuotas 1" },
            new() { IdPlanProducto = 20, Plan = "Plan Cuotas 2" }
        };
        var context = await CrearContextoConDatosAsync(cuotasCobradas: cuotas);
        var factory = CrearFactoryConContexto(context);
        var servicio = new ResolverNombresPlanesServicio(factory, CrearLoggerEventGrid());
 
        var resultado = await servicio.ResolverNombresPlanesAsync("10,20");
 
        Assert.Equal("Plan Cuotas 1, Plan Cuotas 2", resultado);
    }
 
    [Fact]
    public async Task ResolverNombresPlanesAsync_ConDimProductos_DeberiaResolverNombres()
    {
        // Usar CuotasCobradas porque DimProducto.IdPlanProducto/PlanProducto son [NotMapped]
        // y no se persisten. CuotasCobradas tiene el mismo IdPlanProducto para resolución.
        var cuotas = new List<CuotaCobrada>
        {
            new() { IdPlanProducto = 1, Plan = "Plan Básico" },
            new() { IdPlanProducto = 2, Plan = "Plan Full" }
        };
        var context = await CrearContextoConDatosAsync(cuotasCobradas: cuotas);
        var factory = CrearFactoryConContexto(context);
        var servicio = new ResolverNombresPlanesServicio(factory, CrearLoggerEventGrid());
 
        var resultado = await servicio.ResolverNombresPlanesAsync("1,2");
 
        Assert.Equal("Plan Básico, Plan Full", resultado);
    }
 
    [Fact]
    public async Task ResolverNombresPlanesAsync_ConMetricasVentas_DeberiaResolverNombres()
    {
        var metricas = new List<MetricaVentaEjecutivo>
        {
            new() { IdPlanProducto = 30, Plan = "Plan Métricas" }
        };
        var context = await CrearContextoConDatosAsync(metricas: metricas);
        var factory = CrearFactoryConContexto(context);
        var servicio = new ResolverNombresPlanesServicio(factory, CrearLoggerEventGrid());
 
        var resultado = await servicio.ResolverNombresPlanesAsync("30");
 
        Assert.Equal("Plan Métricas", resultado);
    }
 
    [Fact]
    public async Task ResolverNombresPlanesAsync_ConIdNoEncontrado_DeberiaRetornarValorOriginal()
    {
        var factory = CrearFactoryConInMemory();
        var servicio = new ResolverNombresPlanesServicio(factory, CrearLoggerEventGrid());
 
        var resultado = await servicio.ResolverNombresPlanesAsync("999,1000");
 
        Assert.Equal("999,1000", resultado);
    }
 
    [Fact]
    public async Task ResolverNombresPlanesAsync_ConPrioridadCuotasCobradas_DeberiaUsarCuotasAntesQueDimProductos()
    {
        var cuotas = new List<CuotaCobrada>
        {
            new() { IdPlanProducto = 5, Plan = "Desde Cuotas" }
        };
        var dimProductos = new List<DimProducto>
        {
            new() { IdPlanProducto = 5, PlanProducto = "Desde Dim" }
        };
        var context = await CrearContextoConDatosAsync(
            cuotasCobradas: cuotas,
            dimProductos: dimProductos);
        var factory = CrearFactoryConContexto(context);
        var servicio = new ResolverNombresPlanesServicio(factory, CrearLoggerEventGrid());
 
        var resultado = await servicio.ResolverNombresPlanesAsync("5");
 
        Assert.Equal("Desde Cuotas", resultado);
    }
 
    [Fact]
    public async Task ResolverNombresPlanesAsync_ConMezclaIdsYNombres_DeberiaResolverSoloIds()
    {
        var cuotas = new List<CuotaCobrada>
        {
            new() { IdPlanProducto = 1, Plan = "Encontrado" }
        };
        var context = await CrearContextoConDatosAsync(cuotasCobradas: cuotas);
        var factory = CrearFactoryConContexto(context);
        var servicio = new ResolverNombresPlanesServicio(factory, CrearLoggerEventGrid());
 
        var resultado = await servicio.ResolverNombresPlanesAsync("Plan Original, 1, Otro Plan");
 
        Assert.Equal("Plan Original, Encontrado, Otro Plan", resultado);
    }
 
    [Fact]
    public async Task ResolverNombresPlanesAsync_ConIdParcialmenteEncontrado_DeberiaMostrarNombreOId()
    {
        var cuotas = new List<CuotaCobrada>
        {
            new() { IdPlanProducto = 1, Plan = "Encontrado" }
        };
        var context = await CrearContextoConDatosAsync(cuotasCobradas: cuotas);
        var factory = CrearFactoryConContexto(context);
        var servicio = new ResolverNombresPlanesServicio(factory, CrearLoggerEventGrid());
 
        var resultado = await servicio.ResolverNombresPlanesAsync("1,999");
 
        Assert.Equal("Encontrado, 999", resultado);
    }
}