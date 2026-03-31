using Microsoft.EntityFrameworkCore;
using SaludSa.IncentivoFunction.Infrastructure.Entidades;

namespace SaludSa.IncentivoFunction.Infrastructure.DbContext;

/// <summary>
/// DbContext de sólo lectura para consultas sobre Ventas (Ventas, TEMP_HIS_CUB_PRIMER_CUOTA, Documentos).
/// Se instancia por solicitud en el adaptador (no se registra en DI).
/// </summary>
internal class VentasConsultaDbContext : Microsoft.EntityFrameworkCore.DbContext
{
    public VentasConsultaDbContext(DbContextOptions<VentasConsultaDbContext> options)
        : base(options) { }

    public DbSet<VentaLectura> Ventas { get; set; } = null!;

    public DbSet<TempHisCubPrimerCuotaLectura> TempHisCubPrimerCuota { get; set; } = null!;

    public DbSet<DocumentoLectura> Documentos { get; set; } = null!;

    public DbSet<ZonificacionVentaLectura> ZonificacionVenta { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<VentaLectura>(e =>
        {
            e.ToTable("Ventas", "Ventas");
            e.HasKey(v => v.IdVentas);
            e.Property(v => v.IdVentas).ValueGeneratedNever();
            e.Property(v => v.FechaVenta).HasColumnType("datetime2");
            e.Property(v => v.Activo).HasDefaultValue(true);
            e.Property(v => v.IdContratoAffinity).HasColumnType("bigint");
        });

        modelBuilder.Entity<TempHisCubPrimerCuotaLectura>(e =>
        {
            e.HasNoKey();
            e.ToTable("TEMP_HIS_CUB_PRIMER_CUOTA", "Ventas");
            e.Property(c => c.IdClientePlanProducto).HasColumnName("ID_CLIENTE_PLAN_PRODUCTO");
            e.Property(c => c.CmpFechaPagada).HasColumnName("CMP_FECHA_PAGADA").HasColumnType("datetime2");
        });

        modelBuilder.Entity<DocumentoLectura>(e =>
        {
            e.HasNoKey();
            e.ToTable("Documentos", "Ventas");
            e.Property(d => d.IdVentas).HasColumnName("IdVentas");
            e.Property(d => d.CodigoDigitalizacion).HasColumnName("CodigoDigitalizacion");
            e.Property(d => d.FechaGeneracion).HasColumnName("FechaGeneracion").HasColumnType("datetime2");
        });

        modelBuilder.Entity<ZonificacionVentaLectura>(e =>
        {
            e.ToTable("ZonificacionVenta", "Ventas");
            e.HasKey(z => z.IdZonificacionVenta);
            e.Property(z => z.IdZonificacionVenta).ValueGeneratedNever();
            e.Property(z => z.CodigoPerfil).HasMaxLength(100);
        });
    }
}
