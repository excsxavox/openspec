using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones
{
    public class PlanVentaConfiguration : IEntityTypeConfiguration<PlanVenta>
    {
        public void Configure(EntityTypeBuilder<PlanVenta> builder)
        {
            builder.ToTable("PlanVentas", "Ventas");

            builder.HasKey(pv => pv.Id);

            builder.Property(pv => pv.IdVentas)
                   .IsRequired();

            builder.Property(pv => pv.Valor)
                   .HasPrecision(18, 2)
                   .IsRequired();

            builder.Property(pv => pv.PeriodicidadPagoCatalogoId)
                   .HasMaxLength(100)
                   .IsRequired();

            builder.Property(pv => pv.FormaPago)
                   .HasMaxLength(50)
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
            builder.HasOne(pv => pv.Venta)
                   .WithMany(v => v.PlanesVenta)
                   .HasForeignKey(pv => pv.IdVentas)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}