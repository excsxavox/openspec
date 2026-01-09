using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones
{
    public class PagoVentaConfiguration : IEntityTypeConfiguration<PagoVenta>
    {
        public void Configure(EntityTypeBuilder<PagoVenta> builder)
        {
            builder.ToTable("PagoVentas", "Pagos");

            builder.HasKey(pv => pv.Id);

            builder.Property(pv => pv.IdMetodoPagos)
                   .IsRequired();

            builder.Property(pv => pv.IdVentas)
                   .IsRequired();

            builder.Property(pv => pv.Monto)
                   .HasPrecision(18, 2)
                   .IsRequired();

            builder.Property(pv => pv.FechaPago)
                   .IsRequired();

            builder.Property(pv => pv.Activo)
                   .IsRequired()
                   .HasDefaultValue(true);

            builder.Property(pv => pv.FechaCreacion)
                   .IsRequired();

            builder.Property(pv => pv.UsuarioCreacion)
                   .HasMaxLength(100)
                   .IsRequired();

            // Relación
            builder.HasOne(pv => pv.MetodoPago)
                   .WithMany(mp => mp.PagoVentas)
                   .HasForeignKey(pv => pv.IdMetodoPagos)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(pv => pv.DatosFacturacion)
                   .WithOne(df => df.PagoVenta)
                   .HasForeignKey<DatosFacturacion>(df => df.IdPagoVentas)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}