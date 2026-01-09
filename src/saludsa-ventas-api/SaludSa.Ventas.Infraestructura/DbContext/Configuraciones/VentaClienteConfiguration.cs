using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones
{
    public class VentaClienteConfiguration : IEntityTypeConfiguration<VentaCliente>
    {
        public void Configure(EntityTypeBuilder<VentaCliente> builder)
        {
            builder.ToTable("VentaClientes", "Ventas");

            builder.HasKey(vc => vc.Id);

            builder.Property(vc => vc.IdClienteTipo)
                   .IsRequired();

            builder.Property(vc => vc.IdCatRol)
                   .IsRequired();

            builder.Property(vc => vc.Activo)
                   .IsRequired()
                   .HasDefaultValue(true);

            builder.Property(vc => vc.FechaCreacion)
                   .IsRequired();

            builder.Property(vc => vc.UsuarioCreacion)
                   .HasMaxLength(100)
                   .IsRequired();

            builder.Property(vc => vc.UsuarioModificacion)
                   .HasMaxLength(100);

            builder.Property(vc => vc.UsuarioEliminacion)
                   .HasMaxLength(100);
        }
    }
}