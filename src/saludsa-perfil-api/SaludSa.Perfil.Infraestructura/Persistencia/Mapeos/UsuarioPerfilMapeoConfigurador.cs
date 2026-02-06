using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SaludSa.Perfil.Core.Dominio.Entidades;

namespace SaludSa.Perfil.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para la entidad PerfilUsuario
/// </summary>
public class UsuarioPerfilMapeoConfigurador : IEntityTypeConfiguration<PerfilUsuario>
{
    public void Configure(EntityTypeBuilder<PerfilUsuario> builder)
    {
        builder.ToTable("PerfilUsuario");

        // Clave primaria
        builder.HasKey(up => up.IdUsuarioPerfil);

        // Propiedades
        builder.Property(up => up.IdUsuarioPerfil)
            .HasColumnName("IdUsuarioPerfil")
            .IsRequired();

        builder.Property(up => up.IdUsuario)
            .HasColumnName("IdUsuario")
            .IsRequired();

        builder.Property(up => up.IdPerfil)
            .HasColumnName("IdPerfil")
            .IsRequired();

        builder.Property(up => up.IdCompania)
            .HasColumnName("IdCompania")
            .IsRequired();

        builder.Property(up => up.FechaAsignacion)
            .HasColumnName("FechaAsignacion")
            .IsRequired();

        builder.Property(up => up.VigenteDesde)
            .HasColumnName("VigenteDesde")
            .IsRequired();

        builder.Property(up => up.VigenteHasta)
            .HasColumnName("VigenteHasta");

        // Campos de auditoría
        builder.Property(up => up.Activo)
            .HasColumnName("Activo")
            .IsRequired();

        builder.Property(up => up.FechaCreacion)
            .HasColumnName("FechaCreacion")
            .HasColumnType("datetime2")
            .HasConversion(
                new ValueConverter<DateTime, DateTime?>(
                    v => v, // Al escribir a BD: DateTime -> DateTime? (siempre tiene valor)
                    v => v ?? DateTime.MinValue)) // Al leer de BD: DateTime? -> DateTime (NULL -> MinValue)
            .IsRequired();

        builder.Property(up => up.FechaModificacion)
            .HasColumnName("FechaModificacion")
            .HasColumnType("datetime2")
            .HasConversion(
                new ValueConverter<DateTime, DateTime?>(
                    v => v, // Al escribir a BD: DateTime -> DateTime? (siempre tiene valor)
                    v => v ?? DateTime.MinValue)) // Al leer de BD: DateTime? -> DateTime (NULL -> MinValue)
            .IsRequired();

        builder.Property(up => up.FechaEliminacion)
            .HasColumnName("FechaEliminacion");

        builder.Property(up => up.UsuarioCreacion)
            .HasColumnName("UsuarioCreacion")
            .HasMaxLength(100)
            .HasConversion(
                new ValueConverter<string, string?>(
                    v => string.IsNullOrEmpty(v) ? null : v, // Al escribir a BD: string -> string? (vacío -> null)
                    v => v ?? string.Empty)) // Al leer de BD: string? -> string (NULL -> vacío)
            .IsRequired();

        builder.Property(up => up.UsuarioModificacion)
            .HasColumnName("UsuarioModificacion")
            .HasMaxLength(100)
            .HasConversion(
                new ValueConverter<string, string?>(
                    v => string.IsNullOrEmpty(v) ? null : v, // Al escribir a BD: string -> string? (vacío -> null)
                    v => v ?? string.Empty)) // Al leer de BD: string? -> string (NULL -> vacío)
            .IsRequired();

        builder.Property(up => up.UsuarioEliminacion)
            .HasColumnName("UsuarioEliminacion")
            .HasMaxLength(100);

        // Relaciones
        builder.HasOne(up => up.Perfil)
            .WithMany()
            .HasForeignKey(up => up.IdPerfil)
            .OnDelete(DeleteBehavior.Restrict);

        // Índices
        builder.HasIndex(up => up.IdUsuario)
            .HasDatabaseName("IX_UsuarioPerfil_IdUsuario");

        builder.HasIndex(up => up.IdPerfil)
            .HasDatabaseName("IX_UsuarioPerfil_IdPerfil");

        builder.HasIndex(up => up.IdCompania)
            .HasDatabaseName("IX_UsuarioPerfil_IdCompania");

        builder.HasIndex(up => new { up.IdUsuario, up.Activo })
            .HasDatabaseName("IX_UsuarioPerfil_Usuario_Activo");

        builder.HasIndex(up => new { up.VigenteDesde, up.VigenteHasta })
            .HasDatabaseName("IX_UsuarioPerfil_Vigencia");
    }
}

