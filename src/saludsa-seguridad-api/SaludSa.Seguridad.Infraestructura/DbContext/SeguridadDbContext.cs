using Microsoft.EntityFrameworkCore;

namespace SaludSa.Seguridad.Infraestructura.DbContext;

/// <summary>
/// DbContext para el microservicio de Seguridad
/// </summary>
public class SeguridadDbContext : Microsoft.EntityFrameworkCore.DbContext
{
    public SeguridadDbContext(DbContextOptions<SeguridadDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Aplicar todas las configuraciones desde el assembly
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SeguridadDbContext).Assembly);
    }

    // DbSets se agregarán según necesidades futuras
}
