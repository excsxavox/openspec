using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;

namespace SaludSa.Autenticacion.Infraestructura.Persistencia.Mapeos;

public class UsuarioHistorialAccesoMapeoConfigurador : IEntityTypeConfiguration<UsuarioHistorialAcceso>
{
    public void Configure(EntityTypeBuilder<UsuarioHistorialAcceso> builder)
    {
        builder.ToTable("UsuarioHistorialAcceso", "seguridad");

        builder.HasKey(h => h.IdHistorialAcceso);

        builder.Property(h => h.IdHistorialAcceso)
            .IsRequired();

        builder.Property(h => h.IdUsuario);

        builder.Property(h => h.TipoEvento)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(h => h.Descripcion)
            .HasMaxLength(500);

        builder.Property(h => h.IpOrigen)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(h => h.Pais)
            .HasMaxLength(100);

        builder.Property(h => h.Ciudad)
            .HasMaxLength(100);

        builder.Property(h => h.UserAgent)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(h => h.UserAgentHash)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(h => h.FechaEvento)
            .IsRequired();

        builder.Property(h => h.ResultadoEvento)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(h => h.NivelRiesgo)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(h => h.DetallesAdicionales)
            .HasColumnType("nvarchar(max)"); // JSON

        builder.Property(h => h.CorrelationId)
            .HasMaxLength(100);

        builder.Property(h => h.CodigoRespuesta);

        builder.Property(h => h.TiempoEjecucion);

        // Índices
        builder.HasIndex(h => h.IdUsuario);
        builder.HasIndex(h => h.FechaEvento);
        builder.HasIndex(h => h.TipoEvento);
    }
}

