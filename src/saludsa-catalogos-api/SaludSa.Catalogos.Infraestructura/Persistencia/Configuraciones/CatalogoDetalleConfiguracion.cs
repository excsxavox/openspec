using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Entidades = SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;

namespace SaludSa.Catalogos.Infraestructura.Persistencia;

/// <summary>
/// Configuración de Entity Framework para CatalogoDetalle
/// </summary>
public class CatalogoDetalleConfiguracion : IEntityTypeConfiguration<Entidades.CatalogoDetalle>
{
    public void Configure(EntityTypeBuilder<Entidades.CatalogoDetalle> builder)
    {
        // Nombre de tabla y esquema
        builder.ToTable("CatalogoDetalles", "Sistema");

        // Clave primaria
        builder.HasKey(cd => cd.IdCatalogoDetalles);
        builder.Property(cd => cd.IdCatalogoDetalles)
            .HasColumnName("IdCatalogoDetalles")
            .IsRequired();

        // Propiedades específicas
        builder.Property(cd => cd.IdCatalogos)
            .HasColumnName("IdCatalogos")
            .IsRequired();

        builder.Property(cd => cd.IdCatalogoDetallePadre)
            .HasColumnName("IdCatalogoDetallePadre");

        builder.Property(cd => cd.Codigo)
            .HasColumnName("Codigo")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(cd => cd.Valor)
            .HasColumnName("Valor")
            .HasMaxLength(int.MaxValue)
            .IsRequired();

        builder.Property(cd => cd.Orden)
            .HasColumnName("Orden")
            .IsRequired();

        builder.Property(cd => cd.CodigoAffinity)
            .HasColumnName("CodigoAffinity")
            .HasMaxLength(100);

        builder.Property(cd => cd.JsonAffinity)
            .HasColumnName("JsonAffinity")
            .HasMaxLength(int.MaxValue);

        // Campos de auditoría (heredados de EntidadAuditable)
        builder.Property(cd => cd.Activo)
            .HasColumnName("Activo")
            .IsRequired();

        builder.Property(cd => cd.FechaCreacion)
            .HasColumnName("FechaCreacion")
            .IsRequired();

        builder.Property(cd => cd.FechaModificacion)
            .HasColumnName("FechaModificacion")
            .HasColumnType("datetime2")
            .HasConversion(
                new ValueConverter<DateTime, DateTime?>(
                    v => v, // Al escribir a BD: DateTime -> DateTime? (siempre tiene valor)
                    v => v ?? DateTime.MinValue)) // Al leer de BD: DateTime? -> DateTime (NULL -> MinValue)
            .IsRequired();

        builder.Property(cd => cd.FechaEliminacion)
            .HasColumnName("FechaEliminacion");

        builder.Property(cd => cd.UsuarioCreacion)
            .HasColumnName("UsuarioCreacion")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(cd => cd.UsuarioModificacion)
            .HasColumnName("UsuarioModificacion")
            .HasMaxLength(100)
            .IsRequired()
            .HasConversion(new ValueConverter<string, string?>(
                v => v == null || v == string.Empty ? null : v, // Al escribir a BD: string -> string? (vacío -> null)
                v => v ?? string.Empty)); // Al leer de BD: string? -> string (NULL -> vacío)

        builder.Property(cd => cd.UsuarioEliminacion)
            .HasColumnName("UsuarioEliminacion")
            .HasMaxLength(100);

        // Relaciones
        builder.HasOne(cd => cd.Catalogo)
            .WithMany(c => c.CatalogoDetalles)
            .HasForeignKey(cd => cd.IdCatalogos)
            .OnDelete(DeleteBehavior.Restrict);

        // Auto-relación (jerarquía padre-hijo)
        builder.HasOne(cd => cd.CatalogoDetallePadre)
            .WithMany(cd => cd.CatalogoDetallesHijos)
            .HasForeignKey(cd => cd.IdCatalogoDetallePadre)
            .OnDelete(DeleteBehavior.Restrict);

        // Índices
        builder.HasIndex(cd => cd.IdCatalogos)
            .HasDatabaseName("IX_CatalogoDetalles_IdCatalogos");

        builder.HasIndex(cd => cd.IdCatalogoDetallePadre)
            .HasDatabaseName("IX_CatalogoDetalles_IdPadre");

        builder.HasIndex(cd => cd.Orden)
            .HasDatabaseName("IX_CatalogoDetalles_Orden");
    }
}

