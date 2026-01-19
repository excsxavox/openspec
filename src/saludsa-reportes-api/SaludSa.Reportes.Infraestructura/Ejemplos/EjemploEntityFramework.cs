using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using Microsoft.EntityFrameworkCore;

namespace Reportes.Infraestructura.Ejemplos;

/// <summary>
/// Ejemplo de DbContext para usar con Entity Framework Core
/// NOTA: Este es solo un ejemplo. Debes crear tu propio DbContext según tus necesidades.
/// </summary>
public class ReportesDbContext : DbContext
{
    public ReportesDbContext(DbContextOptions<ReportesDbContext> options)
        : base(options)
    {
    }

    // Aquí agregarías tus DbSet según las tablas que necesites
    // public DbSet<Contrato> Contratos { get; set; }
    // public DbSet<Cliente> Clientes { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Aquí configurarías tus entidades
        // modelBuilder.Entity<Contrato>(entity =>
        // {
        //     entity.ToTable("sl_rp_hechos_contratos");
        //     entity.HasKey(e => e.IdClientePlanProducto);
        // });
    }
}

/// <summary>
/// Ejemplo de uso del Factory de DbContext
/// </summary>
public class EjemploEntityFramework
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;

    public EjemploEntityFramework(IFabricDbContextFactory<ReportesDbContext> dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    /// <summary>
    /// Ejemplo usando Entity Framework Core para consultas LINQ
    /// </summary>
    public async Task EjemploConsultaEFAsync()
    {
        // Crear DbContext usando el factory
        await using var context = await _dbContextFactory.CreateDbContextAsync();

        // Ejemplo de consulta LINQ (descomentar cuando tengas las entidades configuradas)
        // var contratos = await context.Contratos
        //     .Where(c => c.FechaVenta >= DateTime.Now.AddMonths(-6))
        //     .Take(100)
        //     .ToListAsync();

        // Ejemplo de consulta SQL directa desde EF
        // var sql = @"
        //     SELECT 
        //         ID_CLIENTE_PLAN_PRODUCTO,
        //         CMP_N_CERTIFICADO,
        //         CMP_FECHA_VENTA
        //     FROM sl_rp_hechos_contratos
        //     WHERE CMP_FECHA_VENTA >= {0}
        //     ORDER BY CMP_FECHA_VENTA DESC";

        // var resultados = await context.Database
        //     .SqlQueryRaw<object>(sql, DateTime.Now.AddMonths(-6))
        //     .ToListAsync();
    }
}

