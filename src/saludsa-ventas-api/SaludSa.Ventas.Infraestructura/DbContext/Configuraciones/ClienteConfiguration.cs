using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones;

public class ClienteConfiguration : IEntityTypeConfiguration<Cliente>
{
    public void Configure(EntityTypeBuilder<Cliente> builder)
    {
        builder.ToTable("Clientes", "Clientes");

        builder.HasKey(c => c.IdClientes);

        builder.Property(c => c.IdPersonas)
               .IsRequired();

        builder.Property(c => c.IdCatGenero)
               .IsRequired();

        builder.Property(c => c.IdCatEstadoCivil)
               .IsRequired();

        builder.Property(c => c.IdCatNacionalidad)
               .IsRequired();

        builder.Property(c => c.IdCatProvinciaNacimiento)
               .IsRequired();

        builder.Property(c => c.FechaNacimiento)
               .IsRequired();

        builder.Property(c => c.IdCatProvinciaResidencia)
               .IsRequired();

        builder.Property(c => c.IdCatCiudadResidencia)
               .IsRequired();

        builder.Property(c => c.IdCatOcupacion)
               .IsRequired();

        builder.Property(c => c.NombreEmpresaTrabajo)
               .HasMaxLength(200);

        builder.Property(c => c.IdCatProvinciaTrabajo)
               .IsRequired(false);

        builder.Property(c => c.IdCatCiudadTrabajo)
               .IsRequired(false);

        builder.Property(c => c.TelefonoTrabajo)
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

        // Relación con Persona (ya configurada en PersonaConfiguration)
        // Relación con Contactos
        builder.HasMany(c => c.Contactos)
               .WithOne(ct => ct.Cliente)
               .HasForeignKey(ct => ct.IdClientes)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
