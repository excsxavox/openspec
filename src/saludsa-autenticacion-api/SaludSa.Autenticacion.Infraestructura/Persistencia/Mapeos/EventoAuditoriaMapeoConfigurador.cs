using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Autenticacion.Nucleo.Autenticacion.Dominio.Entidades;

namespace SaludSa.Autenticacion.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo de EF Core para EventoAuditoria.
/// </summary>
public class EventoAuditoriaMapeoConfigurador : IEntityTypeConfiguration<EventoAuditoria>
{
    public void Configure(EntityTypeBuilder<EventoAuditoria> builder)
    {
        builder.ToTable("EventosAuditoria", "Autenticacion");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .IsRequired()
            .ValueGeneratedNever();

        builder.Property(e => e.IdUsuario)
            .IsRequired();

        builder.Property(e => e.TipoEvento)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(e => e.Descripcion)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(e => e.IpAddress)
            .IsRequired()
            .HasMaxLength(45);

        builder.Property(e => e.UserAgent)
            .HasMaxLength(500);

        builder.Property(e => e.DatosAdicionales)
            .HasMaxLength(2000);

        builder.Property(e => e.Timestamp)
            .IsRequired();

        // Índices para consultas frecuentes
        builder.HasIndex(e => e.IdUsuario)
            .HasDatabaseName("IX_EventosAuditoria_IdUsuario");

        builder.HasIndex(e => e.TipoEvento)
            .HasDatabaseName("IX_EventosAuditoria_TipoEvento");

        builder.HasIndex(e => e.Timestamp)
            .HasDatabaseName("IX_EventosAuditoria_Timestamp");

        builder.HasIndex(e => new { e.IdUsuario, e.Timestamp })
            .HasDatabaseName("IX_EventosAuditoria_IdUsuario_Timestamp");
    }
}
