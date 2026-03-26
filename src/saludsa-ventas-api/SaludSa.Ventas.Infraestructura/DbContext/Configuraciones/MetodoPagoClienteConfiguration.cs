using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones;

public class MetodoPagoClienteConfiguration : IEntityTypeConfiguration<MetodoPagoCliente>
{
    public void Configure(EntityTypeBuilder<MetodoPagoCliente> builder)
    {
        builder.ToTable("MetodosPago", "Clientes");

        builder.HasKey(mp => mp.IdMetodosPago);

        builder.Property(mp => mp.IdClientes)
               .IsRequired();

        builder.Property(mp => mp.IdCatTipoMetodoPago)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(mp => mp.InformacionMetodoPago)
               .IsRequired()
               .HasColumnType("nvarchar(max)");

        builder.Property(mp => mp.Observaciones)
               .HasMaxLength(1000);

        builder.Property(mp => mp.Activo)
               .IsRequired()
               .HasDefaultValue(true);

        builder.Property(mp => mp.FechaCreacion)
               .IsRequired();

        builder.Property(mp => mp.UsuarioCreacion)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(mp => mp.UsuarioModificacion)
               .HasMaxLength(100);

        builder.Property(mp => mp.UsuarioEliminacion)
               .HasMaxLength(100);

        // Relación con Cliente
        builder.HasOne(mp => mp.Cliente)
               .WithMany()
               .HasForeignKey(mp => mp.IdClientes)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
