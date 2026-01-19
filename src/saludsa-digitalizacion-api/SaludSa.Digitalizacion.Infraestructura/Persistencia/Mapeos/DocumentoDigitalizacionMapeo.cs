using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Digitalizacion.Core.Dominio.Entidades;

namespace SaludSa.Digitalizacion.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para DocumentoDigitalizacion
/// </summary>
public class DocumentoDigitalizacionMapeo : IEntityTypeConfiguration<DocumentoDigitalizacion>
{
    public void Configure(EntityTypeBuilder<DocumentoDigitalizacion> builder)
    {
        builder.ToTable("DocumentosDigitalizacion");

        builder.HasKey(d => d.IdDocumento);

        builder.Property(d => d.IdDocumento)
            .IsRequired();

        builder.Property(d => d.IdRegistro)
            .IsRequired();

        builder.Property(d => d.NombreArchivo)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(d => d.RutaArchivo)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(d => d.TipoMime)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(d => d.TamañoBytes)
            .IsRequired();

        builder.Property(d => d.Extension)
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(d => d.FechaCarga)
            .IsRequired();

        builder.Property(d => d.Activo)
            .IsRequired()
            .HasDefaultValue(true);

        // Índices
        builder.HasIndex(d => d.IdRegistro);
        builder.HasIndex(d => new { d.IdRegistro, d.Activo });
    }
}
