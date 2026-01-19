using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Digitalizacion.Core.Dominio.Entidades;

namespace SaludSa.Digitalizacion.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para RegistroDigitalizacion
/// </summary>
public class RegistroDigitalizacionMapeo : IEntityTypeConfiguration<RegistroDigitalizacion>
{
    public void Configure(EntityTypeBuilder<RegistroDigitalizacion> builder)
    {
        builder.ToTable("RegistrosDigitalizacion");

        builder.HasKey(r => r.IdRegistro);

        builder.Property(r => r.IdRegistro)
            .IsRequired();

        builder.Property(r => r.IdSponsor)
            .IsRequired(false);

        builder.Property(r => r.GrupoProducto)
            .HasMaxLength(200)
            .IsRequired(false);

        builder.Property(r => r.Producto)
            .HasMaxLength(200)
            .IsRequired(false);

        builder.Property(r => r.Plan)
            .HasMaxLength(200)
            .IsRequired(false);

        builder.Property(r => r.FechaVenta)
            .IsRequired(false);

        builder.Property(r => r.IdAsesor)
            .IsRequired(false);

        builder.Property(r => r.IdentificacionAsesor)
            .HasMaxLength(50)
            .IsRequired(false);

        builder.Property(r => r.NombreAsesor)
            .HasMaxLength(500)
            .IsRequired(false);

        builder.Property(r => r.IdCliente)
            .IsRequired(false);

        builder.Property(r => r.NombreCliente)
            .HasMaxLength(500)
            .IsRequired(false);

        builder.Property(r => r.IdentificacionCliente)
            .HasMaxLength(50)
            .IsRequired(false);

        builder.Property(r => r.NumCertificado)
            .HasMaxLength(100)
            .IsRequired(false);

        builder.Property(r => r.Estado)
            .HasMaxLength(50)
            .IsRequired()
            .HasDefaultValue("Pendiente");

        builder.Property(r => r.CodigoDigitalizacion)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(r => r.NumeroArchivos)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(r => r.IdAgencia)
            .IsRequired(false);

        builder.Property(r => r.IdRegion)
            .IsRequired(false);

        // Índices
        builder.HasIndex(r => r.CodigoDigitalizacion)
            .IsUnique();

        builder.HasIndex(r => new { r.IdSponsor, r.FechaVenta });
        builder.HasIndex(r => r.IdentificacionCliente);
        builder.HasIndex(r => r.IdentificacionAsesor);
        builder.HasIndex(r => r.NumCertificado);
        builder.HasIndex(r => r.IdAgencia);
        builder.HasIndex(r => r.IdRegion);

        // Relaciones
        builder.HasMany(r => r.Documentos)
            .WithOne(d => d.Registro)
            .HasForeignKey(d => d.IdRegistro)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
