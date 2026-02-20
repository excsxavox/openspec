using Microsoft.EntityFrameworkCore;
using Moq;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Servicios;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ResolverNombresProductosServicio"/>.
/// </summary>
public class ResolverNombresProductosServicioPruebasUnitarias
{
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
        List<DimProducto>? dimProductos = null,
        List<CuotaCobrada>? cuotasCobradas = null,
        List<MetricaVentaEjecutivo>? metricas = null)
    {
        var options = new DbContextOptionsBuilder<ReportesDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new ReportesDbContext(options);
        await context.Database.EnsureCreatedAsync();

        if (dimProductos != null)
        {
            await context.DimProductos.AddRangeAsync(dimProductos);
            await context.SaveChangesAsync();
        }

        if (cuotasCobradas != null)
        {
            await context.CuotasCobradas.AddRangeAsync(cuotasCobradas);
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
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ResolverNombresProductosServicio(null!));
        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public async Task ResolverNombresProductosAsync_ConNull_DeberiaRetornarNull()
    {
        var factory = CrearFactoryConInMemory();
        var servicio = new ResolverNombresProductosServicio(factory);

        var resultado = await servicio.ResolverNombresProductosAsync(null);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ResolverNombresProductosAsync_ConStringVacio_DeberiaRetornarVacio()
    {
        var factory = CrearFactoryConInMemory();
        var servicio = new ResolverNombresProductosServicio(factory);

        var resultado = await servicio.ResolverNombresProductosAsync("");

        Assert.Equal("", resultado);
    }

    [Fact]
    public async Task ResolverNombresProductosAsync_ConTodos_DeberiaRetornarTodos()
    {
        var factory = CrearFactoryConInMemory();
        var servicio = new ResolverNombresProductosServicio(factory);

        var resultado = await servicio.ResolverNombresProductosAsync("Todos");

        Assert.Equal("Todos", resultado);
    }

    [Fact]
    public async Task ResolverNombresProductosAsync_ConTodosConEspacios_DeberiaRetornarTodos()
    {
        var factory = CrearFactoryConInMemory();
        var servicio = new ResolverNombresProductosServicio(factory);

        var resultado = await servicio.ResolverNombresProductosAsync("  Todos  ");

        Assert.Equal("  Todos  ", resultado);
    }

    [Fact]
    public async Task ResolverNombresProductosAsync_ConIdsInvalidos_DeberiaRetornarValorOriginal()
    {
        var factory = CrearFactoryConInMemory();
        var servicio = new ResolverNombresProductosServicio(factory);

        var resultado = await servicio.ResolverNombresProductosAsync("abc,xyz");

        Assert.Equal("abc,xyz", resultado);
    }

    [Fact]
    public async Task ResolverNombresProductosAsync_ConIdCero_DeberiaRetornarValorOriginal()
    {
        var factory = CrearFactoryConInMemory();
        var servicio = new ResolverNombresProductosServicio(factory);

        var resultado = await servicio.ResolverNombresProductosAsync("1,0,2");

        Assert.Equal("1,0,2", resultado);
    }

    [Fact]
    public async Task ResolverNombresProductosAsync_ConDimProductos_DeberiaResolverNombres()
    {
        var dimProductos = new List<DimProducto>
        {
            new() { IdProducto = 1, Producto = "Plan Básico" },
            new() { IdProducto = 2, Producto = "Plan Full" }
        };
        var context = await CrearContextoConDatosAsync(dimProductos: dimProductos);
        var factory = CrearFactoryConContexto(context);
        var servicio = new ResolverNombresProductosServicio(factory);

        var resultado = await servicio.ResolverNombresProductosAsync("1,2");

        Assert.Equal("Plan Básico, Plan Full", resultado);
    }

    [Fact]
    public async Task ResolverNombresProductosAsync_ConCuotasCobradas_DeberiaResolverNombres()
    {
        var cuotas = new List<CuotaCobrada>
        {
            new() { IdProducto = 10, CmpProducto = "Producto Cuotas 1" }
        };
        var context = await CrearContextoConDatosAsync(cuotasCobradas: cuotas);
        var factory = CrearFactoryConContexto(context);
        var servicio = new ResolverNombresProductosServicio(factory);

        var resultado = await servicio.ResolverNombresProductosAsync("10");

        Assert.Equal("Producto Cuotas 1", resultado);
    }

    [Fact]
    public async Task ResolverNombresProductosAsync_ConMetricasVentas_DeberiaResolverNombres()
    {
        var metricas = new List<MetricaVentaEjecutivo>
        {
            new() { IdProducto = 20, NombreProducto = "Producto Métricas" }
        };
        var context = await CrearContextoConDatosAsync(metricas: metricas);
        var factory = CrearFactoryConContexto(context);
        var servicio = new ResolverNombresProductosServicio(factory);

        var resultado = await servicio.ResolverNombresProductosAsync("20");

        Assert.Equal("Producto Métricas", resultado);
    }

    [Fact]
    public async Task ResolverNombresProductosAsync_ConIdNoEncontrado_DeberiaRetornarValorOriginal()
    {
        var factory = CrearFactoryConInMemory();
        var servicio = new ResolverNombresProductosServicio(factory);

        var resultado = await servicio.ResolverNombresProductosAsync("999,1000");

        Assert.Equal("999,1000", resultado);
    }

    [Fact]
    public async Task ResolverNombresProductosAsync_ConPrioridadDimProductos_DeberiaUsarDimAntesQueCuotas()
    {
        var dimProductos = new List<DimProducto>
        {
            new() { IdProducto = 5, Producto = "Desde Dim" }
        };
        var cuotas = new List<CuotaCobrada>
        {
            new() { IdProducto = 5, CmpProducto = "Desde Cuotas" }
        };
        var context = await CrearContextoConDatosAsync(dimProductos: dimProductos, cuotasCobradas: cuotas);
        var factory = CrearFactoryConContexto(context);
        var servicio = new ResolverNombresProductosServicio(factory);

        var resultado = await servicio.ResolverNombresProductosAsync("5");

        Assert.Equal("Desde Dim", resultado);
    }

    [Fact]
    public async Task ResolverNombresProductosAsync_ConIdParcialmenteEncontrado_DeberiaMostrarNombreOId()
    {
        var dimProductos = new List<DimProducto>
        {
            new() { IdProducto = 1, Producto = "Encontrado" }
        };
        var context = await CrearContextoConDatosAsync(dimProductos: dimProductos);
        var factory = CrearFactoryConContexto(context);
        var servicio = new ResolverNombresProductosServicio(factory);

        var resultado = await servicio.ResolverNombresProductosAsync("1,999");

        Assert.Equal("Encontrado, 999", resultado);
    }
}
