using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones
{
    public class VentaConfiguration : IEntityTypeConfiguration<Venta>
    {
        public void Configure(EntityTypeBuilder<Venta> builder)
        {
            builder.ToTable("Ventas", "Ventas");

            builder.HasKey(v => v.Id);

            builder.Property(v => v.IdVentaClientes)
                   .IsRequired();

            builder.Property(v => v.IdCompania)
                   .IsRequired();

            builder.Property(v => v.Estado)
                   .IsRequired()
                   .HasDefaultValue(1); // 1 = Pendiente

            builder.Property(v => v.Activo)
                   .IsRequired()
                   .HasDefaultValue(true);

            builder.Property(v => v.IdUsuarioUnico)
                   .IsRequired();

            builder.Property(v => v.IdUbicacionNodo)
                   .IsRequired();

            builder.Property(v => v.FechaCreacion)
                   .IsRequired();

            builder.Property(v => v.UsuarioCreacion)
                   .HasMaxLength(100)
                   .IsRequired();

            builder.Property(v => v.UsuarioModificacion)
                   .HasMaxLength(100);

            builder.Property(v => v.UsuarioEliminacion)
                   .HasMaxLength(100);

            // Relaciones
            builder.HasOne(v => v.VentaCliente)
                   .WithMany(vc => vc.Ventas)
                   .HasForeignKey(v => v.IdVentaClientes)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(v => v.Certificacion)
                   .WithOne(c => c.Venta)
                   .HasForeignKey<Certificacion>(c => c.IdVentas)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}