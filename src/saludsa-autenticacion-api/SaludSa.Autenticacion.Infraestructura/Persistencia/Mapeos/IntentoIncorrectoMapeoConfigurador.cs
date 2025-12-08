using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Autenticacion.Nucleo.Autenticacion.Dominio.Entidades;

namespace SaludSa.Autenticacion.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo de EF Core para IntentoIncorrecto.
/// </summary>
public class IntentoIncorrectoMapeoConfigurador : IEntityTypeConfiguration<IntentoIncorrecto>
{
    public void Configure(EntityTypeBuilder<IntentoIncorrecto> builder)
    {
        builder.ToTable("IntentosIncorrectos", "Autenticacion");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.Id)
            .IsRequired()
            .ValueGeneratedNever();

        builder.Property(i => i.IdUsuario)
            .IsRequired();

        builder.Property(i => i.Correo)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(i => i.IpAddress)
            .IsRequired()
            .HasMaxLength(45); // IPv6

        builder.Property(i => i.UserAgent)
            .HasMaxLength(500);

        builder.Property(i => i.MotivoFallo)
            .HasMaxLength(500);

        builder.Property(i => i.Timestamp)
            .IsRequired();

        // Índices para consultas frecuentes
        builder.HasIndex(i => i.IdUsuario)
            .HasDatabaseName("IX_IntentosIncorrectos_IdUsuario");

        builder.HasIndex(i => i.IpAddress)
            .HasDatabaseName("IX_IntentosIncorrectos_IpAddress");

        builder.HasIndex(i => i.Timestamp)
            .HasDatabaseName("IX_IntentosIncorrectos_Timestamp");

        builder.HasIndex(i => new { i.IdUsuario, i.Timestamp })
            .HasDatabaseName("IX_IntentosIncorrectos_IdUsuario_Timestamp");
    }
}
