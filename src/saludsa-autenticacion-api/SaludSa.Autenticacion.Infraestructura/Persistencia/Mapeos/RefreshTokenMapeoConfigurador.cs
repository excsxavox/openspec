using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;

namespace SaludSa.Autenticacion.Infraestructura.Persistencia.Mapeos;

public class RefreshTokenMapeoConfigurador : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshToken", "seguridad");

        builder.HasKey(r => r.IdRefreshToken);

        builder.Property(r => r.IdRefreshToken)
            .IsRequired();

        builder.Property(r => r.IdUsuario)
            .IsRequired();

        builder.Property(r => r.IdSesion);

        builder.Property(r => r.TokenHash)
            .HasMaxLength(64) // SHA-256 = 64 caracteres hex
            .IsRequired();

        builder.Property(r => r.FechaEmision)
            .IsRequired();

        builder.Property(r => r.FechaExpiracion)
            .IsRequired();

        builder.Property(r => r.EstaRevocado)
            .IsRequired();

        builder.Property(r => r.FechaRevocacion);

        builder.Property(r => r.MotivoRevocacion)
            .HasMaxLength(100);

        builder.Property(r => r.IdTokenPredecesor);

        builder.Property(r => r.IpOrigen)
            .HasMaxLength(50)
            .IsRequired();

        // Índices
        builder.HasIndex(r => r.TokenHash).IsUnique();
        builder.HasIndex(r => r.IdUsuario);
        builder.HasIndex(r => r.IdSesion);
    }
}

