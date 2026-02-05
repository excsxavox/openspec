using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SaludSa.Menu.Core.Dominio.Entidades;

namespace SaludSa.Menu.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para la entidad ComponenteUiPermiso
/// </summary>
public class ComponenteUiPermisoMapeoConfigurador : IEntityTypeConfiguration<ComponenteUiPermiso>
{
    /// <summary>
    /// Configura el mapeo de la entidad ComponenteUiPermiso a la tabla ComponenteUiPermiso
    /// </summary>
    /// <param name="builder">Constructor de configuración de la entidad</param>
    public void Configure(EntityTypeBuilder<ComponenteUiPermiso> builder)
    {
        builder.ToTable("ComponenteUiPermiso");

        // Clave primaria
        builder.HasKey(cup => cup.IdComponenteUiPermiso);

        // Propiedades
        builder.Property(cup => cup.IdComponenteUiPermiso)
            .HasColumnName("IdComponenteUiPermiso")
            .IsRequired();

        builder.Property(cup => cup.IdComponenteUI)
            .HasColumnName("IdComponenteUI")
            .IsRequired();

        builder.Property(cup => cup.IdPermiso)
            .HasColumnName("IdPermiso")
            .IsRequired();

        builder.Property(cup => cup.Permitido)
            .HasColumnName("Permitido")
            .IsRequired();

        // Campos de auditoría
        builder.Property(cup => cup.Activo)
            .HasColumnName("Activo")
            .IsRequired();

        builder.Property(cup => cup.FechaCreacion)
            .HasColumnName("FechaCreacion")
            .HasColumnType("datetime2")
            .HasConversion(
                new ValueConverter<DateTime, DateTime?>(
                    v => v, // Al escribir a BD: DateTime -> DateTime? (siempre tiene valor)
                    v => v ?? DateTime.MinValue)) // Al leer de BD: DateTime? -> DateTime (NULL -> MinValue)
            .IsRequired();

        builder.Property(cup => cup.FechaModificacion)
            .HasColumnName("FechaModificacion")
            .HasColumnType("datetime2")
            .HasConversion(
                new ValueConverter<DateTime, DateTime?>(
                    v => v, // Al escribir a BD: DateTime -> DateTime? (siempre tiene valor)
                    v => v ?? DateTime.MinValue)) // Al leer de BD: DateTime? -> DateTime (NULL -> MinValue)
            .IsRequired();

        builder.Property(cup => cup.FechaEliminacion)
            .HasColumnName("FechaEliminacion");

        builder.Property(cup => cup.UsuarioCreacion)
            .HasColumnName("UsuarioCreacion")
            .HasMaxLength(100)
            .HasConversion(
                new ValueConverter<string, string?>(
                    v => string.IsNullOrEmpty(v) ? null : v, // Al escribir a BD: string -> string? (vacío -> null)
                    v => v ?? string.Empty)) // Al leer de BD: string? -> string (NULL -> vacío)
            .IsRequired();

        builder.Property(cup => cup.UsuarioModificacion)
            .HasColumnName("UsuarioModificacion")
            .HasMaxLength(100)
            .HasConversion(
                new ValueConverter<string, string?>(
                    v => string.IsNullOrEmpty(v) ? null : v, // Al escribir a BD: string -> string? (vacío -> null)
                    v => v ?? string.Empty)) // Al leer de BD: string? -> string (NULL -> vacío)
            .IsRequired();

        builder.Property(cup => cup.UsuarioEliminacion)
            .HasColumnName("UsuarioEliminacion")
            .HasMaxLength(100);

        // Relaciones
        builder.HasOne(cup => cup.ComponenteUI)
            .WithMany(c => c.ComponenteUiPermisos)
            .HasForeignKey(cup => cup.IdComponenteUI)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(cup => cup.Permiso)
            .WithMany(p => p.ComponenteUiPermisos)
            .HasForeignKey(cup => cup.IdPermiso)
            .OnDelete(DeleteBehavior.Restrict);

        // Índices
        builder.HasIndex(cup => cup.IdComponenteUI)
            .HasDatabaseName("IX_ComponenteUiPermiso_IdComponenteUI");

        builder.HasIndex(cup => cup.IdPermiso)
            .HasDatabaseName("IX_ComponenteUiPermiso_IdPermiso");

        builder.HasIndex(cup => new { cup.IdComponenteUI, cup.IdPermiso })
            .IsUnique()
            .HasDatabaseName("IX_ComponenteUiPermiso_Componente_Permiso");

        builder.HasIndex(cup => cup.Activo)
            .HasDatabaseName("IX_ComponenteUiPermiso_Activo");
    }
}

