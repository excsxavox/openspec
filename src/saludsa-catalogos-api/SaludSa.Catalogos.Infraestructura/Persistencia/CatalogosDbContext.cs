using Microsoft.EntityFrameworkCore;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;

namespace SaludSa.Catalogos.Infraestructura.Persistencia;

/// <summary>
/// Contexto de base de datos para Catálogos
/// </summary>
public class CatalogosDbContext : DbContext
{
    public CatalogosDbContext(DbContextOptions<CatalogosDbContext> options) : base(options)
    {
    }

    public DbSet<CatalogoMaestro> CatalogosMaestros { get; set; }
    public DbSet<CatalogoDetalle> CatalogosDetalles { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Aplicar configuraciones
        modelBuilder.ApplyConfiguration(new CatalogoMaestroConfiguracion());
        modelBuilder.ApplyConfiguration(new CatalogoDetalleConfiguracion());
    }
}







