using Microsoft.EntityFrameworkCore;
using Entidades = SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;

namespace SaludSa.Catalogos.Infraestructura.Persistencia;

/// <summary>
/// Contexto de base de datos para Catálogos
/// </summary>
public class CatalogosDbContext : DbContext
{
    public CatalogosDbContext(DbContextOptions<CatalogosDbContext> options) : base(options)
    {
    }

    public DbSet<Entidades.Catalogo> Catalogos { get; set; }
    public DbSet<Entidades.CatalogoDetalle> CatalogoDetalles { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Aplicar configuraciones
        modelBuilder.ApplyConfiguration(new CatalogoConfiguracion());
        modelBuilder.ApplyConfiguration(new CatalogoDetalleConfiguracion());
    }
}







