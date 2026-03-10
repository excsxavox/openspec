using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Incentivo.Dominio.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones;

/// <summary>
/// Configuración de Entity Framework para la entidad Regla
/// </summary>
public class ReglaConfiguration : IEntityTypeConfiguration<Regla>
{
    public void Configure(EntityTypeBuilder<Regla> builder)
    {
        builder.ToTable("Regla", "Incentivos");

        builder.HasKey(r => r.IdRegla);

        builder.Property(r => r.IdRegla)
               .ValueGeneratedNever();

        builder.Property(r => r.IdApi)
               .IsRequired();

        builder.Property(r => r.ParametrosEntrada)
               .HasColumnType("nvarchar(max)")
               .IsRequired(false);

        builder.Property(r => r.ParametrosSalida)
               .HasColumnType("nvarchar(max)")
               .IsRequired(false);

        builder.HasOne<ApiIncentivo>()
               .WithMany()
               .HasForeignKey(r => r.IdApi)
               .OnDelete(DeleteBehavior.Restrict);

        builder.ConfigureAuditoria();
    }
}
