using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones;

/// <summary>
/// Configuración de Entity Framework para la entidad Contacto
/// </summary>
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

        builder.Property(c => c.IdCatTipoContacto)
               .ConfigureCatalogoRequerido();

        builder.Property(c => c.Correo)
               .HasMaxLength(200)
               .IsRequired();

        // JSON de teléfonos: [{"IdCatTipoTelefono":"guid","numero":"...","orden":n},...] sin límite de tamaño (nvarchar(max))
        builder.Property(c => c.Telefonos)
               .IsRequired();

        builder.Property(c => c.IdAffinity)
               .IsRequired(false);

        builder.Property(c => c.IdVentas)
               .IsRequired(false);

        builder.ConfigureAuditoria();

        builder.HasIndex(c => c.IdAffinity)
               .HasDatabaseName("IX_Contactos_IdAffinity")
               .HasFilter("[IdAffinity] IS NOT NULL");

        // Índice único compuesto: IdClientes + Identificacion
        // No puede existir el mismo número de identificación para el mismo cliente
        builder.HasIndex(c => new { c.IdClientes, c.Identificacion })
               .IsUnique()
               .HasDatabaseName("IX_Contactos_IdClientes_Identificacion");

        // IdVentas es solo columna de referencia (sin FK); índice para búsquedas
        builder.HasIndex(c => c.IdVentas)
               .HasDatabaseName("IX_Contactos_IdVentas");

        // Relación con Cliente (ya configurada en ClienteConfiguration)
    }
}
