using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Incentivo.Dominio.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones;

/// <summary>
/// Configuración de Entity Framework para la tabla puente IncentivoParametroIncentivo.
/// </summary>
public class IncentivoParametroIncentivoConfiguration : IEntityTypeConfiguration<IncentivoParametroIncentivo>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<IncentivoParametroIncentivo> builder)
    {
        builder.ToTable("IncentivoParametroIncentivo", "Incentivos");

        builder.HasKey(e => new { e.IdIncentivo, e.IdIncentivoParametros });

        builder.Property(e => e.IdIncentivo)
               .IsRequired();

        builder.Property(e => e.IdIncentivoParametros)
               .IsRequired();

        builder.HasOne<Incentivo>()
               .WithMany()
               .HasForeignKey(e => e.IdIncentivo)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<IncentivoParametros>()
               .WithMany()
               .HasForeignKey(e => e.IdIncentivoParametros)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => e.IdIncentivoParametros)
               .HasDatabaseName("IX_IncentivoParametroIncentivo_IdIncentivoParametros");
    }
}
