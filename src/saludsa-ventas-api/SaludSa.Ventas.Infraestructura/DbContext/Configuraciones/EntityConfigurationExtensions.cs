using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones;

/// <summary>
/// Extensiones para simplificar la configuración de entidades en Entity Framework Core
/// </summary>
public static class EntityConfigurationExtensions
{
    /// <summary>
    /// Configura una propiedad de catálogo con longitud máxima de 100 caracteres y requerida
    /// Funciona tanto para propiedades nullable como no-nullable
    /// </summary>
    public static PropertyBuilder<string> ConfigureCatalogoRequerido(this PropertyBuilder<string> propertyBuilder)
    {
        return propertyBuilder
            .HasMaxLength(100)
            .IsRequired();
    }

    /// <summary>
    /// Configura una propiedad de catálogo nullable con longitud máxima de 100 caracteres y requerida
    /// </summary>
    public static PropertyBuilder<string?> ConfigureCatalogoRequeridoNullable(this PropertyBuilder<string?> propertyBuilder)
    {
        return propertyBuilder
            .HasMaxLength(100)
            .IsRequired();
    }

    /// <summary>
    /// Configura una propiedad de catálogo con longitud máxima de 100 caracteres y opcional
    /// Funciona tanto para propiedades nullable como no-nullable
    /// </summary>
    public static PropertyBuilder<string> ConfigureCatalogoOpcional(this PropertyBuilder<string> propertyBuilder)
    {
        return propertyBuilder
            .HasMaxLength(100)
            .IsRequired(false);
    }

    /// <summary>
    /// Configura una propiedad de catálogo nullable con longitud máxima de 100 caracteres y opcional
    /// </summary>
    public static PropertyBuilder<string?> ConfigureCatalogoOpcionalNullable(this PropertyBuilder<string?> propertyBuilder)
    {
        return propertyBuilder
            .HasMaxLength(100)
            .IsRequired(false);
    }

    /// <summary>
    /// Configura las propiedades de auditoría estándar para entidades que heredan de EntidadAuditable
    /// </summary>
    public static EntityTypeBuilder<TEntity> ConfigureAuditoria<TEntity>(
        this EntityTypeBuilder<TEntity> builder) where TEntity : EntidadAuditable
    {
        builder.Property(e => e.Activo)
               .IsRequired()
               .HasDefaultValue(true);

        // FechaCreacion y FechaModificacion son DateTime (no nullable) en EntidadAuditable
        // Pero en la base de datos pueden ser NULL (registros antiguos)
        // Usar conversión para manejar NULL: convertir NULL a DateTime.MinValue al leer de la BD
        // ValueConverter<DateTime, DateTime?>: TModel (C#) -> TProvider (BD)
        builder.Property(e => e.FechaCreacion)
               .HasColumnType("datetime2")
               .HasConversion(
                   new ValueConverter<DateTime, DateTime?>(
                       v => v, // Al escribir a BD: DateTime -> DateTime? (siempre tiene valor)
                       v => v ?? DateTime.MinValue)); // Al leer de BD: DateTime? -> DateTime (NULL -> MinValue)
        
        builder.Property(e => e.FechaModificacion)
               .HasColumnType("datetime2")
               .HasConversion(
                   new ValueConverter<DateTime, DateTime?>(
                       v => v, // Al escribir a BD: DateTime -> DateTime? (siempre tiene valor)
                       v => v ?? DateTime.MinValue)); // Al leer de BD: DateTime? -> DateTime (NULL -> MinValue)

        // FechaEliminacion es DateTime? (nullable), se configura automáticamente como opcional
        builder.Property(e => e.FechaEliminacion);

        // UsuarioCreacion es string (no nullable) en EntidadAuditable
        // Pero en la base de datos pueden ser NULL (registros antiguos)
        // Usar conversión para manejar NULL: convertir NULL a string vacío al leer de la BD
        // ValueConverter<string, string?>: TModel (C#) -> TProvider (BD)
        builder.Property(e => e.UsuarioCreacion)
               .HasMaxLength(100)
               .HasConversion(
                   new ValueConverter<string, string?>(
                       v => string.IsNullOrEmpty(v) ? null : v, // Al escribir a BD: string -> string? (vacío -> null)
                       v => v ?? string.Empty)); // Al leer de BD: string? -> string (NULL -> vacío)

        // UsuarioModificacion es string (no nullable) en EntidadAuditable
        // Pero en la base de datos pueden ser NULL (registros antiguos)
        // Usar conversión para manejar NULL: convertir NULL a string vacío al leer de la BD
        // ValueConverter<string, string?>: TModel (C#) -> TProvider (BD)
        builder.Property(e => e.UsuarioModificacion)
               .HasMaxLength(100)
               .HasConversion(
                   new ValueConverter<string, string?>(
                       v => string.IsNullOrEmpty(v) ? null : v, // Al escribir a BD: string -> string? (vacío -> null)
                       v => v ?? string.Empty)); // Al leer de BD: string? -> string (NULL -> vacío)

        // UsuarioEliminacion es string? (nullable), se configura automáticamente como opcional
        builder.Property(e => e.UsuarioEliminacion)
               .HasMaxLength(100);

        return builder;
    }
}
