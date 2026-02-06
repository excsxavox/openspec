using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SaludSa.Perfil.Core.Dominio.Entidades;

namespace SaludSa.Perfil.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para la entidad PerfilPermiso
/// </summary>
public class PerfilPermisoMapeoConfigurador : IEntityTypeConfiguration<PerfilPermiso>
{
    public void Configure(EntityTypeBuilder<PerfilPermiso> builder)
    {
        builder.ToTable("PerfilPermisos");

        // Clave primaria
        builder.HasKey(pp => pp.IdPerfilPermiso);

        // Propiedades
        builder.Property(pp => pp.IdPerfilPermiso)
            .HasColumnName("IdPerfilPermiso")
            .IsRequired()
            .ValueGeneratedOnAdd();

        builder.Property(pp => pp.IdPerfil)
            .HasColumnName("IdPerfil")
            .IsRequired();

        builder.Property(pp => pp.IdPermiso)
            .HasColumnName("IdPermiso")
            .IsRequired();

        builder.Property(pp => pp.Permitido)
            .HasColumnName("Permitido")
            .IsRequired();

        // Campos de auditoría
        builder.Property(pp => pp.Activo)
            .HasColumnName("Activo")
            .IsRequired();

        builder.Property(pp => pp.FechaCreacion)
            .HasColumnName("FechaCreacion")
            .HasColumnType("datetime2")
            .HasConversion(
                new ValueConverter<DateTime, DateTime?>(
                    v => v, // Al escribir a BD: DateTime -> DateTime? (siempre tiene valor)
                    v => v ?? DateTime.MinValue)) // Al leer de BD: DateTime? -> DateTime (NULL -> MinValue)
            .IsRequired();

        builder.Property(pp => pp.FechaModificacion)
            .HasColumnName("FechaModificacion")
            .HasColumnType("datetime2")
            .HasConversion(
                new ValueConverter<DateTime, DateTime?>(
                    v => v, // Al escribir a BD: DateTime -> DateTime? (siempre tiene valor)
                    v => v ?? DateTime.MinValue)) // Al leer de BD: DateTime? -> DateTime (NULL -> MinValue)
            .IsRequired();

        builder.Property(pp => pp.FechaEliminacion)
            .HasColumnName("FechaEliminacion");

        builder.Property(pp => pp.UsuarioCreacion)
            .HasColumnName("UsuarioCreacion")
            .HasMaxLength(100)
            .HasConversion(
                new ValueConverter<string, string?>(
                    v => string.IsNullOrEmpty(v) ? null : v, // Al escribir a BD: string -> string? (vacío -> null)
                    v => v ?? string.Empty)) // Al leer de BD: string? -> string (NULL -> vacío)
            .IsRequired();

        builder.Property(pp => pp.UsuarioModificacion)
            .HasColumnName("UsuarioModificacion")
            .HasMaxLength(100)
            .HasConversion(
                new ValueConverter<string, string?>(
                    v => string.IsNullOrEmpty(v) ? null : v, // Al escribir a BD: string -> string? (vacío -> null)
                    v => v ?? string.Empty)) // Al leer de BD: string? -> string (NULL -> vacío)
            .IsRequired();

        builder.Property(pp => pp.UsuarioEliminacion)
            .HasColumnName("UsuarioEliminacion")
            .HasMaxLength(100);

        // Relaciones
        builder.HasOne(pp => pp.Perfil)
            .WithMany(p => p.PerfilPermisos)
            .HasForeignKey(pp => pp.IdPerfil)
            .OnDelete(DeleteBehavior.Restrict);

        // Permiso ahora está en otro microservicio (Menu), solo mantenemos el GUID sin FK

        // Índices
        builder.HasIndex(pp => new { pp.IdPerfil, pp.IdPermiso })
            .IsUnique()
            .HasDatabaseName("IX_PerfilPermisos_Perfil_Permiso");

        builder.HasIndex(pp => pp.IdPerfil)
            .HasDatabaseName("IX_PerfilPermisos_IdPerfil");

        builder.HasIndex(pp => pp.IdPermiso)
            .HasDatabaseName("IX_PerfilPermisos_IdPermiso");

        builder.HasIndex(pp => pp.Activo)
            .HasDatabaseName("IX_PerfilPermisos_Activo");
    }
}

