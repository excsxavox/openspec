using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones
{
    public class DigitalizacionConfiguration : IEntityTypeConfiguration<Digitalizacion>
    {
        public void Configure(EntityTypeBuilder<Digitalizacion> builder)
        {
            builder.ToTable("Digitalizaciones", "Ventas");

            builder.HasKey(d => d.Id);

            builder.Property(d => d.IdVentas)
                   .IsRequired();

            builder.Property(d => d.IdAlmacenamientoBlob)
                   .HasMaxLength(500)
                   .IsRequired();

            builder.Property(d => d.Activo)
                   .IsRequired()
                   .HasDefaultValue(true);

            builder.Property(d => d.FechaCreacion)
                   .IsRequired();

            builder.Property(d => d.UsuarioCreacion)
                   .HasMaxLength(100)
                   .IsRequired();

            // Relación
            builder.HasOne(d => d.Venta)
                   .WithMany(v => v.Digitalizaciones)
                   .HasForeignKey(d => d.IdVentas)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}