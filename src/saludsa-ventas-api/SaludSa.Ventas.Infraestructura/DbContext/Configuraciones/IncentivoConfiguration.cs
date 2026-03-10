using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Incentivo.Dominio.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones;

/// <summary>
/// Configuración de Entity Framework para la entidad Incentivo
/// </summary>
public class IncentivoConfiguration : IEntityTypeConfiguration<Incentivo>
{
    public void Configure(EntityTypeBuilder<Incentivo> builder)
    {
        builder.ToTable("Incentivo", "Incentivos");

        builder.HasKey(i => i.IdIncentivo);

        builder.Property(i => i.IdIncentivo)
               .ValueGeneratedNever();

        builder.Property(i => i.IdTipoIncentivo)
               .IsRequired();

        builder.Property(i => i.IdCompania)
               .IsRequired();

        builder.Property(i => i.Codigo)
               .HasMaxLength(50)
               .IsRequired();

        builder.Property(i => i.Descripcion)
               .HasMaxLength(500)
               .IsRequired(false);

        builder.ConfigureAuditoria();
    }
}
