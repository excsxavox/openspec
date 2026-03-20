using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones;

/// <summary>
/// Configuración de Entity Framework para la entidad Interviniente
/// </summary>
public class IntervinienteConfiguration : IEntityTypeConfiguration<Interviniente>
{
    public void Configure(EntityTypeBuilder<Interviniente> builder)
    {
        builder.ToTable("Intervinientes", "Clientes");

        builder.HasKey(p => p.IdIntervinientes);

        builder.Property(p => p.IdCompania)
               .IsRequired();

        builder.Property(p => p.IdCatTipoIdentificacion)
               .ConfigureCatalogoRequerido();

        builder.Property(p => p.NumeroIdentificacion)
               .HasMaxLength(50)
               .IsRequired(false);  // Nullable para permitir empresas sin número de identificación personal

        builder.Property(p => p.Nombres)
               .HasMaxLength(200)
               .IsRequired(false);  // Nullable para permitir empresas sin nombres personales

        builder.Property(p => p.Apellidos)
               .HasMaxLength(200)
               .IsRequired(false);  // Nullable para permitir empresas sin apellidos personales

        builder.Property(p => p.RazonSocial)
               .HasMaxLength(500);

        builder.Property(p => p.NombreComercial)
               .HasMaxLength(500);

        builder.Property(p => p.GiroNegocio)
               .HasMaxLength(500);

        builder.Property(p => p.IdCatProvincia)
               .ConfigureCatalogoOpcionalNullable();

        builder.Property(p => p.IdCatCiudad)
               .ConfigureCatalogoOpcionalNullable();

        builder.Property(p => p.Direccion)
               .HasMaxLength(500)
               .IsRequired();

        builder.Property(p => p.Telefono)
               .HasMaxLength(20)
               .IsRequired(false);  // Opcional

        builder.Property(p => p.Celular)
               .HasMaxLength(20);

        builder.Property(p => p.CorreoElectronico)
               .HasMaxLength(200)
               .IsRequired(false);  // Opcional

        builder.Property(p => p.IdAffinity)
               .IsRequired(false);

        builder.Property(p => p.FechaFallecimiento)
               .HasColumnType("datetime2")
               .IsRequired(false);

        builder.ConfigureAuditoria();

        builder.HasIndex(p => p.IdAffinity)
               .HasDatabaseName("IX_Intervinientes_IdAffinity")
               .HasFilter("[IdAffinity] IS NOT NULL");

        // Índice no único para búsquedas por IdCompania + NumeroIdentificacion.
        builder.HasIndex(p => new { p.IdCompania, p.NumeroIdentificacion })
               .HasDatabaseName("IX_Intervinientes_IdCompania_NumeroIdentificacion");

        // Índice para listado desde intervinientes: filtro Activo + IdCompania (sponsor).
        builder.HasIndex(p => new { p.Activo, p.IdCompania })
               .HasDatabaseName("IX_Intervinientes_Activo_IdCompania");

        // Relación con Cliente (1:0..1)
        builder.HasOne(p => p.Cliente)
               .WithOne(c => c.Interviniente)
               .HasForeignKey<Cliente>(c => c.IdIntervinientes)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
