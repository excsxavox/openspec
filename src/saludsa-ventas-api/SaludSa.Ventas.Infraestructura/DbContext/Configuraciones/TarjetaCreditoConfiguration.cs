using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones
{
    public class TarjetaCreditoConfiguration : IEntityTypeConfiguration<TarjetaCredito>
    {
        public void Configure(EntityTypeBuilder<TarjetaCredito> builder)
        {
            builder.ToTable("TarjetaCreditos", "Pagos");

            builder.HasKey(tc => tc.Id);

            builder.Property(tc => tc.IdMetodoPagos)
                   .IsRequired();

            builder.Property(tc => tc.NumeroTarjeta)
                   .HasMaxLength(50)
                   .IsRequired();

            builder.Property(tc => tc.TitularTarjeta)
                   .HasMaxLength(200)
                   .IsRequired();

            builder.Property(tc => tc.FechaExpiracion)
                   .HasMaxLength(10)
                   .IsRequired();

            builder.Property(tc => tc.TipoTarjeta)
                   .HasMaxLength(50)
                   .IsRequired();

            builder.Property(tc => tc.Activo)
                   .IsRequired()
                   .HasDefaultValue(true);

            builder.Property(tc => tc.FechaCreacion)
                   .IsRequired();

            builder.Property(tc => tc.UsuarioCreacion)
                   .HasMaxLength(100)
                   .IsRequired();

            // Relación
            builder.HasOne(tc => tc.MetodoPago)
                   .WithOne(mp => mp.TarjetaCredito)
                   .HasForeignKey<TarjetaCredito>(tc => tc.IdMetodoPagos)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}