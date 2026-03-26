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
               .ConfigureCatalogoOpcionalNullable();

        builder.Property(c => c.IdCatEstadoCivil)
               .ConfigureCatalogoOpcionalNullable();

        builder.Property(c => c.IdCatNacionalidad)
               .ConfigureCatalogoOpcionalNullable();

        builder.Property(c => c.IdCatProvinciaNacimiento)
               .ConfigureCatalogoOpcionalNullable();

        builder.Property(c => c.FechaNacimiento)
               .IsRequired(false);

        builder.Property(c => c.IdCatProvinciaResidencia)
               .ConfigureCatalogoOpcionalNullable();

        builder.Property(c => c.IdCatCiudadResidencia)
               .ConfigureCatalogoOpcionalNullable();

        builder.Property(c => c.IdCatOcupacion)
               .ConfigureCatalogoOpcionalNullable();

        builder.Property(c => c.NombreEmpresaTrabajo)
               .HasMaxLength(200);

        builder.Property(c => c.IdCatProvinciaTrabajo)
               .ConfigureCatalogoOpcionalNullable();

        builder.Property(c => c.IdCatCiudadTrabajo)
               .ConfigureCatalogoOpcionalNullable();

        builder.Property(c => c.TelefonoTrabajo)
               .HasMaxLength(20);

        builder.Property(c => c.IdAffinity)
               .IsRequired(false);

        builder.ConfigureAuditoria();

        builder.HasIndex(c => c.IdAffinity)
               .HasDatabaseName("IX_Clientes_IdAffinity")
               .HasFilter("[IdAffinity] IS NOT NULL");

        // Índice para listado de clientes: filtro Activo y orden por FechaCreacion (paginación).
        builder.HasIndex(c => new { c.Activo, c.FechaCreacion })
               .HasDatabaseName("IX_Clientes_Activo_FechaCreacion")
               .IsDescending(false, true);  // FechaCreacion DESC para listado "más recientes primero"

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
