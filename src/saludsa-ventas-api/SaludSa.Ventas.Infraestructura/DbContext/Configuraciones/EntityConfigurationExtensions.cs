using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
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

        builder.Property(e => e.FechaCreacion)
               .IsRequired()
               .HasDefaultValueSql("GETUTCDATE()");

        builder.Property(e => e.FechaModificacion)
               .IsRequired()
               .HasDefaultValueSql("GETUTCDATE()");

        builder.Property(e => e.FechaEliminacion);

        builder.Property(e => e.UsuarioCreacion)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(e => e.UsuarioModificacion)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(e => e.UsuarioEliminacion)
               .HasMaxLength(100);

        return builder;
    }
}
