using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Incentivo.Dominio.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones;

/// <summary>
/// Configuración de Entity Framework para la entidad IncentivoParametros
/// </summary>
public class IncentivoParametrosConfiguration : IEntityTypeConfiguration<IncentivoParametros>
{
    private const int LongitudMaximaRelacionId = 200;

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<IncentivoParametros> builder)
    {
        builder.ToTable("IncentivoParametros", "Incentivos");

        builder.HasKey(i => i.IdIncentivoParametros);

        builder.Property(i => i.IdIncentivoParametros)
               .ValueGeneratedNever();

        builder.Property(i => i.Descripcion)
               .HasMaxLength(500)
               .IsRequired(false);

        builder.Property(i => i.Tipo)
               .HasMaxLength(20)
               .IsRequired();

        builder.Property(i => i.Valor)
               .HasMaxLength(500)
               .IsRequired(false);

        builder.Property(i => i.Parametro)
               .HasMaxLength(200)
               .IsRequired(false);

        builder.Property(i => i.TipoParametro)
               .HasMaxLength(50)
               .IsRequired(false);

        builder.Property(i => i.CalculoExtra)
               .HasColumnType("nvarchar(max)")
               .IsRequired(false);

        builder.Property(i => i.VigenciaDesde)
               .HasColumnType("date")
               .IsRequired();

        builder.Property(i => i.VigenciaHasta)
               .HasColumnType("date")
               .IsRequired(false);

        builder.Property(i => i.RelacionId)
               .HasMaxLength(LongitudMaximaRelacionId)
               .IsRequired(false);

        builder.Property(i => i.ValorMinimo)
               .HasMaxLength(500)
               .IsRequired(false);

        builder.Property(i => i.ValorMaximo)
               .HasMaxLength(500)
               .IsRequired(false);

        builder.Property(i => i.CodigoPerfil)
               .HasMaxLength(500)
               .IsRequired(false);

        builder.Property(i => i.IdPerfil)
               .IsRequired(false);

        builder.Property(i => i.IdCompania)
               .IsRequired(false);

        builder.ConfigureAuditoria();
    }
}
