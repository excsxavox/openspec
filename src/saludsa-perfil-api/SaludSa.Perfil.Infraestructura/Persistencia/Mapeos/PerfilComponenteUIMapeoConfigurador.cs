using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SaludSa.Perfil.Core.Dominio.Entidades;

namespace SaludSa.Perfil.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para la entidad PerfilComponenteUI
/// </summary>
public class PerfilComponenteUIMapeoConfigurador : IEntityTypeConfiguration<PerfilComponenteUI>
{
    public void Configure(EntityTypeBuilder<PerfilComponenteUI> builder)
    {
        builder.ToTable("PerfilComponentesUI");

        // Clave primaria
        builder.HasKey(pc => pc.IdPerfilComponente);

        // Propiedades
        builder.Property(pc => pc.IdPerfilComponente)
            .HasColumnName("IdPerfilComponente")
            .IsRequired();

        builder.Property(pc => pc.IdPerfil)
            .HasColumnName("IdPerfil")
            .IsRequired();

        builder.Property(pc => pc.IdComponenteUI)
            .HasColumnName("IdComponenteUI")
            .IsRequired();

        builder.Property(pc => pc.EsVisible)
            .HasColumnName("EsVisible")
            .IsRequired();

        // Campos de auditoría
        builder.Property(pc => pc.Activo)
            .HasColumnName("Activo")
            .IsRequired();

        builder.Property(pc => pc.FechaCreacion)
            .HasColumnName("FechaCreacion")
            .HasColumnType("datetime2")
            .HasConversion(
                new ValueConverter<DateTime, DateTime?>(
                    v => v, // Al escribir a BD: DateTime -> DateTime? (siempre tiene valor)
                    v => v ?? DateTime.MinValue)) // Al leer de BD: DateTime? -> DateTime (NULL -> MinValue)
            .IsRequired();

        builder.Property(pc => pc.FechaModificacion)
            .HasColumnName("FechaModificacion")
            .HasColumnType("datetime2")
            .HasConversion(
                new ValueConverter<DateTime, DateTime?>(
                    v => v, // Al escribir a BD: DateTime -> DateTime? (siempre tiene valor)
                    v => v ?? DateTime.MinValue)) // Al leer de BD: DateTime? -> DateTime (NULL -> MinValue)
            .IsRequired();

        builder.Property(pc => pc.FechaEliminacion)
            .HasColumnName("FechaEliminacion");

        builder.Property(pc => pc.UsuarioCreacion)
            .HasColumnName("UsuarioCreacion")
            .HasMaxLength(100)
            .HasConversion(
                new ValueConverter<string, string?>(
                    v => string.IsNullOrEmpty(v) ? null : v, // Al escribir a BD: string -> string? (vacío -> null)
                    v => v ?? string.Empty)) // Al leer de BD: string? -> string (NULL -> vacío)
            .IsRequired();

        builder.Property(pc => pc.UsuarioModificacion)
            .HasColumnName("UsuarioModificacion")
            .HasMaxLength(100)
            .HasConversion(
                new ValueConverter<string, string?>(
                    v => string.IsNullOrEmpty(v) ? null : v, // Al escribir a BD: string -> string? (vacío -> null)
                    v => v ?? string.Empty)) // Al leer de BD: string? -> string (NULL -> vacío)
            .IsRequired();

        builder.Property(pc => pc.UsuarioEliminacion)
            .HasColumnName("UsuarioEliminacion")
            .HasMaxLength(100);

        // Relaciones (solo con Perfil, ComponenteUI está en otro microservicio)
        builder.HasOne(pc => pc.Perfil)
            .WithMany(p => p.PerfilComponentesUI)
            .HasForeignKey(pc => pc.IdPerfil)
            .OnDelete(DeleteBehavior.Restrict);

        // Índices
        builder.HasIndex(pc => new { pc.IdPerfil, pc.IdComponenteUI })
            .IsUnique()
            .HasDatabaseName("IX_PerfilComponentesUI_Perfil_Componente");

        builder.HasIndex(pc => pc.IdPerfil)
            .HasDatabaseName("IX_PerfilComponentesUI_IdPerfil");

        builder.HasIndex(pc => pc.IdComponenteUI)
            .HasDatabaseName("IX_PerfilComponentesUI_IdComponenteUI");

        builder.HasIndex(pc => pc.Activo)
            .HasDatabaseName("IX_PerfilComponentesUI_Activo");
    }
}

