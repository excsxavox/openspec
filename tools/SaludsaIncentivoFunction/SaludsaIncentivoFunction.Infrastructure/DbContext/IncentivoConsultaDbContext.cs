using Microsoft.EntityFrameworkCore;
using SaludSa.IncentivoFunction.Infrastructure.Entidades;

namespace SaludSa.IncentivoFunction.Infrastructure.DbContext;

/// <summary>
/// DbContext de sólo lectura para consultas sobre Incentivos.Incentivo.
/// Se instancia por solicitud en el adaptador (no se registra en DI).
/// </summary>
internal class IncentivoConsultaDbContext : Microsoft.EntityFrameworkCore.DbContext
{
    public IncentivoConsultaDbContext(DbContextOptions<IncentivoConsultaDbContext> options)
        : base(options) { }

    public DbSet<IncentivoLectura> Incentivos { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<IncentivoLectura>(e =>
        {
            e.ToTable("Incentivo", "Incentivos");
            e.HasKey(i => i.Id);
            e.Property(i => i.Codigo).HasMaxLength(256);
            e.Property(i => i.Descripcion).HasMaxLength(2000);
            e.Property(i => i.FechaCreacion).HasColumnType("datetime2");
        });
    }
}
