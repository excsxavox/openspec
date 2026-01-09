using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones
{
    public class MetodoPagoConfiguration : IEntityTypeConfiguration<MetodoPago>
    {
        public void Configure(EntityTypeBuilder<MetodoPago> builder)
        {
            builder.ToTable("MetodoPagos", "Pagos");

            builder.HasKey(mp => mp.Id);

            builder.Property(mp => mp.IdCompania)
                   .IsRequired();

            builder.Property(mp => mp.Tipo)
                   .HasMaxLength(50)
                   .IsRequired();

            builder.Property(mp => mp.Activo)
                   .IsRequired()
                   .HasDefaultValue(true);

            builder.Property(mp => mp.FechaCreacion)
                   .IsRequired();

            builder.Property(mp => mp.UsuarioCreacion)
                   .HasMaxLength(100)
                   .IsRequired();
        }
    }
}