using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Incentivo.Dominio.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones;

/// <summary>
/// Configuración de Entity Framework para la entidad IncentivoApiRegla
/// </summary>
public class IncentivoApiReglaConfiguration : IEntityTypeConfiguration<IncentivoApiRegla>
{
    public void Configure(EntityTypeBuilder<IncentivoApiRegla> builder)
    {
        builder.ToTable("IncentivoApiRegla", "Incentivos");

        builder.HasKey(i => i.IdIncentivoApiRegla);

        builder.Property(i => i.IdIncentivoApiRegla)
               .ValueGeneratedNever();

        builder.Property(i => i.IdIncentivo)
               .IsRequired();

        builder.Property(i => i.IdApi)
               .IsRequired();

        builder.Property(i => i.IdRegla)
               .IsRequired();

        builder.HasOne<Incentivo>()
               .WithMany()
               .HasForeignKey(r => r.IdIncentivo)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApiIncentivo>()
               .WithMany()
               .HasForeignKey(r => r.IdApi)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Regla>()
               .WithMany()
               .HasForeignKey(r => r.IdRegla)
               .OnDelete(DeleteBehavior.Restrict);

        builder.ConfigureAuditoria();
    }
}
