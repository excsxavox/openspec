using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Entidades = SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;

namespace SaludSa.Catalogos.Infraestructura.Persistencia;

/// <summary>
/// Configuración de Entity Framework para Catalogo
/// </summary>
public class CatalogoConfiguracion : IEntityTypeConfiguration<Entidades.Catalogo>
{
    public void Configure(EntityTypeBuilder<Entidades.Catalogo> builder)
    {
        // Nombre de tabla y esquema
        builder.ToTable("Catalogo", "Sistema");

        // Clave primaria
        builder.HasKey(c => c.IdCatalogos);
        builder.Property(c => c.IdCatalogos)
            .HasColumnName("IdCatalogos")
            .IsRequired();

        // Propiedad IdCompania (opcional)
        builder.Property(c => c.IdCompania)
            .HasColumnName("IdCompanias");

        // Propiedades específicas
        builder.Property(c => c.Codigo)
            .HasColumnName("Codigo")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(c => c.Valor)
            .HasColumnName("Valor")
            .HasMaxLength(int.MaxValue)
            .IsRequired();

        // Campos de auditoría (heredados de EntidadAuditable)
        builder.Property(c => c.Activo)
            .HasColumnName("Activo")
            .IsRequired();

        builder.Property(c => c.FechaCreacion)
            .HasColumnName("FechaCreacion")
            .IsRequired();

        builder.Property(c => c.FechaModificacion)
            .HasColumnName("FechaModificacion")
            .HasColumnType("datetime2")
            .HasConversion(
                new ValueConverter<DateTime, DateTime?>(
                    v => v, // Al escribir a BD: DateTime -> DateTime? (siempre tiene valor)
                    v => v ?? DateTime.MinValue)) // Al leer de BD: DateTime? -> DateTime (NULL -> MinValue)
            .IsRequired();

        builder.Property(c => c.FechaEliminacion)
            .HasColumnName("FechaEliminacion");

        builder.Property(c => c.UsuarioCreacion)
            .HasColumnName("UsuarioCreacion")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(c => c.UsuarioModificacion)
            .HasColumnName("UsuarioModificacion")
            .HasMaxLength(100)
            .IsRequired()
            .HasConversion(new ValueConverter<string, string?>(
                v => v == null || v == string.Empty ? null : v, // Al escribir a BD: string -> string? (vacío -> null)
                v => v ?? string.Empty)); // Al leer de BD: string? -> string (NULL -> vacío)

        builder.Property(c => c.UsuarioEliminacion)
            .HasColumnName("UsuarioEliminacion")
            .HasMaxLength(100);

        // Relaciones
        builder.HasMany(c => c.CatalogoDetalles)
            .WithOne(cd => cd.Catalogo)
            .HasForeignKey(cd => cd.IdCatalogos)
            .OnDelete(DeleteBehavior.Restrict);

        // Índices
        builder.HasIndex(c => c.Codigo)
            .IsUnique()
            .HasDatabaseName("UK_Catalogo_Codigo");

        builder.HasIndex(c => c.IdCompania)
            .HasDatabaseName("IX_Catalogo_IdCompania");
    }
}

