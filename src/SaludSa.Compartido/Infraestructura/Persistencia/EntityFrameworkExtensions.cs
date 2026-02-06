using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Compartido.Infraestructura.Persistencia;

/// <summary>
/// Extensiones para simplificar la configuración de entidades en Entity Framework Core
/// </summary>
public static class EntityFrameworkExtensions
{
    /// <summary>
    /// Configura las propiedades de auditoría estándar para entidades que heredan de EntidadAuditable
    /// </summary>
    /// <typeparam name="TEntity">Tipo de entidad que hereda de EntidadAuditable</typeparam>
    /// <param name="builder">Constructor de configuración de la entidad</param>
    /// <returns>El mismo constructor para permitir encadenamiento de métodos</returns>
    public static EntityTypeBuilder<TEntity> ConfigureAuditoria<TEntity>(
        this EntityTypeBuilder<TEntity> builder) where TEntity : EntidadAuditable
    {
        builder.Property(e => e.Activo)
            .HasColumnName("Activo")
            .IsRequired();

        // FechaCreacion y FechaModificacion son DateTime (no nullable) en EntidadAuditable
        // Pero en la base de datos pueden ser NULL (registros antiguos)
        // Usar conversión para manejar NULL: convertir NULL a DateTime.MinValue al leer de la BD
        // ValueConverter<DateTime, DateTime?>: TModel (C#) -> TProvider (BD)
        builder.Property(e => e.FechaCreacion)
            .HasColumnName("FechaCreacion")
            .HasColumnType("datetime2")
            .HasConversion(
                new ValueConverter<DateTime, DateTime?>(
                    v => v, // Al escribir a BD: DateTime -> DateTime? (siempre tiene valor)
                    v => v ?? DateTime.MinValue)) // Al leer de BD: DateTime? -> DateTime (NULL -> MinValue)
            .IsRequired();

        builder.Property(e => e.FechaModificacion)
            .HasColumnName("FechaModificacion")
            .HasColumnType("datetime2")
            .HasConversion(
                new ValueConverter<DateTime, DateTime?>(
                    v => v, // Al escribir a BD: DateTime -> DateTime? (siempre tiene valor)
                    v => v ?? DateTime.MinValue)) // Al leer de BD: DateTime? -> DateTime (NULL -> MinValue)
            .IsRequired();

        // FechaEliminacion es DateTime? (nullable), se configura automáticamente como opcional
        builder.Property(e => e.FechaEliminacion)
            .HasColumnName("FechaEliminacion");

        // UsuarioCreacion es string (no nullable) en EntidadAuditable
        // Pero en la base de datos pueden ser NULL (registros antiguos)
        // Usar conversión para manejar NULL: convertir NULL a string vacío al leer de la BD
        // ValueConverter<string, string?>: TModel (C#) -> TProvider (BD)
        builder.Property(e => e.UsuarioCreacion)
            .HasColumnName("UsuarioCreacion")
            .HasMaxLength(100)
            .HasConversion(
                new ValueConverter<string, string?>(
                    v => string.IsNullOrEmpty(v) ? null : v, // Al escribir a BD: string -> string? (vacío -> null)
                    v => v ?? string.Empty)) // Al leer de BD: string? -> string (NULL -> vacío)
            .IsRequired();

        // UsuarioModificacion es string (no nullable) en EntidadAuditable
        // Pero en la base de datos pueden ser NULL (registros antiguos)
        // Usar conversión para manejar NULL: convertir NULL a string vacío al leer de la BD
        // ValueConverter<string, string?>: TModel (C#) -> TProvider (BD)
        builder.Property(e => e.UsuarioModificacion)
            .HasColumnName("UsuarioModificacion")
            .HasMaxLength(100)
            .HasConversion(
                new ValueConverter<string, string?>(
                    v => string.IsNullOrEmpty(v) ? null : v, // Al escribir a BD: string -> string? (vacío -> null)
                    v => v ?? string.Empty)) // Al leer de BD: string? -> string (NULL -> vacío)
            .IsRequired();

        // UsuarioEliminacion es string? (nullable), se configura automáticamente como opcional
        builder.Property(e => e.UsuarioEliminacion)
            .HasColumnName("UsuarioEliminacion")
            .HasMaxLength(100);

        return builder;
    }
}
