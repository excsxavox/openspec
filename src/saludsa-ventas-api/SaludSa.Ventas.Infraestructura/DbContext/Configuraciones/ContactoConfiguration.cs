using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones;

public class ContactoConfiguration : IEntityTypeConfiguration<Contacto>
{
    public void Configure(EntityTypeBuilder<Contacto> builder)
    {
        builder.ToTable("Contactos", "Clientes");

        builder.HasKey(c => c.IdContactos);

        builder.Property(c => c.IdClientes)
               .IsRequired();

        builder.Property(c => c.Identificacion)
               .HasMaxLength(50)
               .IsRequired();

        builder.Property(c => c.Nombres)
               .HasMaxLength(200)
               .IsRequired();

        builder.Property(c => c.Apellidos)
               .HasMaxLength(200)
               .IsRequired();

        builder.Property(c => c.Correo)
               .HasMaxLength(200)
               .IsRequired();

        builder.Property(c => c.Telefono1)
               .HasMaxLength(20)
               .IsRequired();

        builder.Property(c => c.Telefono2)
               .HasMaxLength(20);

        builder.Property(c => c.Telefono3)
               .HasMaxLength(20);

        builder.Property(c => c.Activo)
               .IsRequired()
               .HasDefaultValue(true);

        builder.Property(c => c.FechaCreacion)
               .IsRequired();

        builder.Property(c => c.FechaModificacion)
               .IsRequired();

        builder.Property(c => c.FechaEliminacion);

        builder.Property(c => c.UsuarioCreacion)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(c => c.UsuarioModificacion)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(c => c.UsuarioEliminacion)
               .HasMaxLength(100);

        // Relación con Cliente (ya configurada en ClienteConfiguration)
    }
}
