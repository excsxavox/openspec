using Microsoft.EntityFrameworkCore;
using Reportes.Infraestructura.Entidades;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;

namespace Reportes.Infraestructura.Data;

/// <summary>
/// DbContext para consultas a Microsoft Fabric usando Entity Framework Core
/// </summary>
public class ReportesDbContext : DbContext
{
    public DbSet<DetalleVenta> DetalleVentas { get; set; }

    public ReportesDbContext(DbContextOptions<ReportesDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configurar la entidad DetalleVenta
        modelBuilder.Entity<DetalleVenta>(entity =>
        {
            entity.ToTable("sl_rp_detalle_ventas");
            entity.HasNoKey(); // La tabla no tiene clave primaria definida
        });
    }
}

