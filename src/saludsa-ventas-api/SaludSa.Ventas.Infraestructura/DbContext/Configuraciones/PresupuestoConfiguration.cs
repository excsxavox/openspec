using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Incentivo.Dominio.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones;

/// <summary>
/// Configuración de Entity Framework para la entidad Presupuesto
/// </summary>
public class PresupuestoConfiguration : IEntityTypeConfiguration<Presupuesto>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Presupuesto> builder)
    {
        builder.ToTable("Presupuesto", "Incentivos");

        builder.HasKey(p => p.IdPresupuesto);

        builder.Property(p => p.IdPresupuesto)
               .ValueGeneratedNever();

        builder.Property(p => p.IdCompania)
               .IsRequired();

        builder.Property(p => p.IdLugar)
               .IsRequired();

        builder.Property(p => p.Mes)
               .HasColumnType("date")
               .IsRequired();

        builder.Property(p => p.NumeroVendedores)
               .IsRequired();

        builder.Property(p => p.NumeroEmpresas)
               .IsRequired();

        builder.Property(p => p.NumeroGerente)
               .IsRequired();

        builder.ConfigureAuditoria();
    }
}
