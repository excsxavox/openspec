using Microsoft.EntityFrameworkCore;
using Reportes.Infraestructura.Entidades;

namespace Reportes.Infraestructura.Data;

/// <summary>
/// DbContext para la base de datos transaccional de Reportes (descargas).
/// Almacena registros de descargas con secuencial para nombres de archivo.
/// </summary>
public class ReportesDescargasDbContext : DbContext
{
    /// <summary>
    /// Conjunto de registros de descargas de reportes.
    /// </summary>
    public DbSet<RegistroDescargaReporte> DescargasReportes { get; set; }

    /// <summary>
    /// Inicializa una instancia del contexto.
    /// </summary>
    public ReportesDescargasDbContext(DbContextOptions<ReportesDescargasDbContext> options)
        : base(options)
    {
    }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<RegistroDescargaReporte>(entity =>
        {
            entity.ToTable("DescargasReportes", "dbo");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).UseIdentityColumn();
            entity.Property(e => e.TipoReporte).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Usuario).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Secuencial).IsRequired();
            entity.Property(e => e.FechaDescarga).IsRequired();

            entity.HasIndex(e => e.TipoReporte)
                .HasDatabaseName("IX_DescargasReportes_TipoReporte");
        });
    }
}
