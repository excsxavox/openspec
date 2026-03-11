using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Incentivo.Dominio.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones;

/// <summary>
/// Configuración de Entity Framework para la entidad Api (esquema Incentivo.Api)
/// </summary>
public class ApiConfiguration : IEntityTypeConfiguration<Api>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Api> builder)
    {
        builder.ToTable("Api", "Incentivos");

        builder.HasKey(a => a.IdApi);

        builder.Property(a => a.IdApi)
               .ValueGeneratedNever();

        builder.Property(a => a.Ruta)
               .HasMaxLength(500)
               .IsRequired();

        builder.Property(a => a.Tipo)
               .HasMaxLength(50)
               .IsRequired();

        builder.Property(a => a.ParametrosEntrada)
               .HasColumnType("nvarchar(max)")
               .IsRequired(false);

        builder.Property(a => a.ParametrosSalida)
               .HasColumnType("nvarchar(max)")
               .IsRequired(false);

        builder.Property(a => a.Query)
               .HasColumnType("nvarchar(max)")
               .IsRequired(false);

        builder.ConfigureAuditoria();
    }
}
