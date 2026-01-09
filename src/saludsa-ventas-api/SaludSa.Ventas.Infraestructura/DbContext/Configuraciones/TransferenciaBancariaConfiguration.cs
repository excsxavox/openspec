using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones
{
    public class TransferenciaBancariaConfiguration : IEntityTypeConfiguration<TransferenciaBancaria>
    {
        public void Configure(EntityTypeBuilder<TransferenciaBancaria> builder)
        {
            builder.ToTable("TransferenciaBancarias", "Pagos");

            builder.HasKey(tb => tb.Id);

            builder.Property(tb => tb.IdMetodoPagos)
                   .IsRequired();

            builder.Property(tb => tb.NombreBanco)
                   .HasMaxLength(100)
                   .IsRequired();

            builder.Property(tb => tb.NumeroCuenta)
                   .HasMaxLength(50)
                   .IsRequired();

            builder.Property(tb => tb.TipoCuenta)
                   .HasMaxLength(50)
                   .IsRequired();

            builder.Property(tb => tb.Activo)
                   .IsRequired()
                   .HasDefaultValue(true);

            builder.Property(tb => tb.FechaCreacion)
                   .IsRequired();

            builder.Property(tb => tb.UsuarioCreacion)
                   .HasMaxLength(100)
                   .IsRequired();

            // Relación
            builder.HasOne(tb => tb.MetodoPago)
                   .WithOne(mp => mp.TransferenciaBancaria)
                   .HasForeignKey<TransferenciaBancaria>(tb => tb.IdMetodoPagos)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}