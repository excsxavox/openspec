using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones;

/// <summary>
/// Configuración de Entity Framework para la entidad Cliente
/// </summary>
public class ClienteConfiguration : IEntityTypeConfiguration<Cliente>
{
    public void Configure(EntityTypeBuilder<Cliente> builder)
    {
        builder.ToTable("Clientes", "Clientes");

        builder.HasKey(c => c.IdClientes);

        builder.Property(c => c.IdIntervinientes)
               .IsRequired();

        builder.Property(c => c.IdCatGenero)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(c => c.IdCatEstadoCivil)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(c => c.IdCatNacionalidad)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(c => c.IdCatProvinciaNacimiento)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(c => c.FechaNacimiento)
               .IsRequired(false);

        builder.Property(c => c.IdCatProvinciaResidencia)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(c => c.IdCatCiudadResidencia)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(c => c.IdCatOcupacion)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(c => c.NombreEmpresaTrabajo)
               .HasMaxLength(200);

        builder.Property(c => c.IdCatProvinciaTrabajo)
               .HasMaxLength(100)
               .IsRequired(false);

        builder.Property(c => c.IdCatCiudadTrabajo)
               .HasMaxLength(100)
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

        // Relación con Interviniente (ya configurada en IntervinienteConfiguration)
        // Relación con Contactos
        builder.HasMany(c => c.Contactos)
               .WithOne(ct => ct.Cliente)
               .HasForeignKey(ct => ct.IdClientes)
               .OnDelete(DeleteBehavior.Restrict);

        // Relación con Direcciones
        builder.HasMany(c => c.Direcciones)
               .WithOne(cd => cd.Cliente)
               .HasForeignKey(cd => cd.IdClientes)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
