using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones
{
    public class CertificacionConfiguration : IEntityTypeConfiguration<Certificacion>
    {
        public void Configure(EntityTypeBuilder<Certificacion> builder)
        {
            builder.ToTable("Certificaciones", "Ventas");

            builder.HasKey(c => c.Id);

            builder.Property(c => c.IdVentas)
                   .IsRequired();

            builder.Property(c => c.IdCertificacionExterna)
                   .HasMaxLength(200)
                   .IsRequired();

            builder.HasIndex(c => c.IdCertificacionExterna)
                   .IsUnique();

            builder.Property(c => c.GeneradoEn)
                   .IsRequired();

            builder.Property(c => c.IdGeneradoPorUsuario)
                   .IsRequired();

            builder.Property(c => c.Activo)
                   .IsRequired()
                   .HasDefaultValue(true);

            builder.Property(c => c.FechaCreacion)
                   .IsRequired();

            builder.Property(c => c.UsuarioCreacion)
                   .HasMaxLength(100)
                   .IsRequired();
        }
    }
}