using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Incentivo.Dominio.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones;

/// <summary>
/// Configuración de Entity Framework para la entidad ApiReglaEntrada
/// </summary>
public class ApiReglaEntradaConfiguration : IEntityTypeConfiguration<ApiReglaEntrada>
{
    public void Configure(EntityTypeBuilder<ApiReglaEntrada> builder)
    {
        builder.ToTable("ApiReglaEntrada", "Incentivos");

        builder.HasKey(a => a.IdApiReglaEntrada);

        builder.Property(a => a.IdApiReglaEntrada)
               .ValueGeneratedNever();

        builder.Property(a => a.IdIncentivoApiRegla)
               .IsRequired();

        builder.Property(a => a.IdApi)
               .IsRequired();

        builder.Property(a => a.IdRegla)
               .IsRequired();

        builder.Property(a => a.ParametroApi)
               .HasMaxLength(200)
               .IsRequired();

        builder.Property(a => a.ParametroRegla)
               .HasMaxLength(200)
               .IsRequired();

        builder.HasOne<IncentivoApiRegla>()
               .WithMany()
               .HasForeignKey(a => a.IdIncentivoApiRegla)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApiIncentivo>()
               .WithMany()
               .HasForeignKey(a => a.IdApi)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Regla>()
               .WithMany()
               .HasForeignKey(a => a.IdRegla)
               .OnDelete(DeleteBehavior.Restrict);

        builder.ConfigureAuditoria();
    }
}
