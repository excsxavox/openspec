using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones;

/// <summary>
/// Configuración de Entity Framework para la entidad Documento
/// </summary>
public class DocumentoConfiguration : IEntityTypeConfiguration<Documento>
{
    public void Configure(EntityTypeBuilder<Documento> builder)
    {
        builder.ToTable("Documentos", "Ventas");

        builder.HasKey(d => d.IdDocumentos);

        builder.Property(d => d.IdVentas)
               .IsRequired();

        builder.Property(d => d.IdCatTipoDocumento)
               .IsRequired();

        builder.Property(d => d.NumeroCertificado)
               .HasMaxLength(200)
               .IsRequired(false);

        // Nota: Se eliminó el índice único de NumeroCertificado
        // El número de certificado puede repetirse y se discrimina por Empresa, Plan y Producto

        builder.Property(d => d.Repositorio)
               .HasMaxLength(500)
               .IsRequired();

        builder.Property(d => d.NombreArchivo)
               .HasMaxLength(500)
               .IsRequired();

        builder.Property(d => d.Extension)
               .HasMaxLength(50)
               .IsRequired();

        builder.Property(d => d.Tamanio)
               .IsRequired();

        builder.Property(d => d.IdCatEstadoDocumento)
               .IsRequired();

        builder.Property(d => d.IdGeneradoPorUsuario)
               .IsRequired();

        builder.Property(d => d.FechaGeneracion)
               .IsRequired(false);

        builder.Property(d => d.ReferenciaExterna)
               .HasMaxLength(200);

        builder.Property(d => d.IdContratoAffinity)
               .IsRequired(false);

        builder.Property(d => d.CodigoDigitalizacion)
               .HasColumnName("CodigoDigitalizacion")
               .HasMaxLength(200)
               .IsRequired(false);

        builder.Property(d => d.Activo)
               .IsRequired()
               .HasDefaultValue(true);

        builder.Property(d => d.FechaCreacion)
               .IsRequired();

        builder.Property(d => d.UsuarioCreacion)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(d => d.UsuarioModificacion)
               .HasMaxLength(100);

        builder.Property(d => d.UsuarioEliminacion)
               .HasMaxLength(100);

        // Relación con Venta
        builder.HasOne(d => d.Venta)
               .WithMany(v => v.Documentos)
               .HasForeignKey(d => d.IdVentas)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
