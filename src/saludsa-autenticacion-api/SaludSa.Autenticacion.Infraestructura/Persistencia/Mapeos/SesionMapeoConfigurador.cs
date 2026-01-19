using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;

namespace SaludSa.Autenticacion.Infraestructura.Persistencia.Mapeos;

public class SesionMapeoConfigurador : IEntityTypeConfiguration<Sesion>
{
    public void Configure(EntityTypeBuilder<Sesion> builder)
    {
        builder.ToTable("Sesion", "seguridad");

        builder.HasKey(s => s.IdSesion);

        builder.Property(s => s.IdSesion)
            .IsRequired();

        builder.Property(s => s.IdUsuario)
            .IsRequired();

        builder.Property(s => s.FechaInicio)
            .IsRequired();

        builder.Property(s => s.FechaUltimaActividad)
            .IsRequired();

        builder.Property(s => s.FechaExpiracion)
            .IsRequired();

        builder.Property(s => s.IpOrigen)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(s => s.UserAgent)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(s => s.UserAgentHash)
            .HasMaxLength(64) // SHA-256 = 64 caracteres hex
            .IsRequired();

        builder.Property(s => s.EstaActiva)
            .IsRequired();

        builder.Property(s => s.MotivoFinalizacion)
            .HasMaxLength(100);

        builder.Property(s => s.FechaFinalizacion);

        // Índices
        builder.HasIndex(s => s.IdUsuario);
        builder.HasIndex(s => new { s.IdUsuario, s.EstaActiva });
    }
}

