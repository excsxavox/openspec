using Microsoft.EntityFrameworkCore;
using SaludSa.IncentivoFunction.Infrastructure.Entidades;

namespace SaludSa.IncentivoFunction.Infrastructure.DbContext;

/// <summary>
/// DbContext mínimo y de sólo lectura para consultas sobre Ventas.Ventas.
/// Se instancia por solicitud en el adaptador (no se registra en DI).
/// </summary>
internal class VentasConsultaDbContext : Microsoft.EntityFrameworkCore.DbContext
{
    public VentasConsultaDbContext(DbContextOptions<VentasConsultaDbContext> options)
        : base(options) { }

    public DbSet<VentaLectura> Ventas { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<VentaLectura>(e =>
        {
            e.ToTable("Ventas", "Ventas");
            e.HasKey(v => v.IdVentas);
            e.Property(v => v.IdVentas).ValueGeneratedNever();
            e.Property(v => v.FechaVenta).HasColumnType("datetime2");
            e.Property(v => v.Activo).HasDefaultValue(true);
        });
    }
}
