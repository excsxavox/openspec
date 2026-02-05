using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para la entidad JerarquiaZona
/// </summary>
public class JerarquiaZonaMapeoConfigurador : IEntityTypeConfiguration<JerarquiaZona>
{
    public void Configure(EntityTypeBuilder<JerarquiaZona> builder)
    {
        // Nombre de tabla
        builder.ToTable("JerarquiaZonas");

        // Clave primaria
        builder.HasKey(e => e.IdZona);

        builder.Property(e => e.IdZona)
            .HasColumnName("IdZona")
            .IsRequired();

        // Propiedades
        builder.Property(e => e.IdCompania)
            .HasColumnName("IdCompania")
            .IsRequired();

        builder.Property(e => e.IdAffinity)
            .HasColumnName("IdAffinity");

        builder.Property(e => e.IdZonaPadre)
            .HasColumnName("IdZonaPadre");

        builder.Property(e => e.TipoZona)
            .HasColumnName("TipoZona")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(e => e.NombreZona)
            .HasColumnName("NombreZona")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(e => e.RutaZona)
            .HasColumnName("RutaZona")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(e => e.Nivel)
            .HasColumnName("Nivel")
            .IsRequired();

        builder.Property(e => e.Activo)
            .HasColumnName("Activo")
            .IsRequired();

        builder.Property(e => e.FechaCreacion)
            .HasColumnName("FechaCreacion")
            .IsRequired();

        builder.Property(e => e.FechaModificacion)
            .HasColumnName("FechaModificacion")
            .HasColumnType("datetime2")
            .HasConversion(
                new ValueConverter<DateTime, DateTime?>(
                    v => v, // Al escribir a BD: DateTime -> DateTime? (siempre tiene valor)
                    v => v ?? DateTime.MinValue)) // Al leer de BD: DateTime? -> DateTime (NULL -> MinValue)
            .IsRequired();

        builder.Property(e => e.FechaEliminacion)
            .HasColumnName("FechaEliminacion");

        builder.Property(e => e.UsuarioCreacion)
            .HasColumnName("UsuarioCreacion")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(e => e.UsuarioModificacion)
            .HasColumnName("UsuarioModificacion")
            .HasMaxLength(100)
            .IsRequired()
            .HasConversion(new ValueConverter<string, string?>(
                v => v == null || v == string.Empty ? null : v, // Al escribir a BD: string -> string? (vacío -> null)
                v => v ?? string.Empty)); // Al leer de BD: string? -> string (NULL -> vacío)

        builder.Property(e => e.UsuarioEliminacion)
            .HasColumnName("UsuarioEliminacion")
            .HasMaxLength(100);

        // Índices
        builder.HasIndex(e => e.IdCompania)
            .HasDatabaseName("IX_JerarquiaZonas_IdCompania");

        builder.HasIndex(e => e.IdZonaPadre)
            .HasDatabaseName("IX_JerarquiaZonas_IdZonaPadre");

        builder.HasIndex(e => e.TipoZona)
            .HasDatabaseName("IX_JerarquiaZonas_TipoZona");

        builder.HasIndex(e => e.RutaZona)
            .HasDatabaseName("IX_JerarquiaZonas_RutaZona");

        builder.HasIndex(e => e.Activo)
            .HasDatabaseName("IX_JerarquiaZonas_Activo");

        // Relaciones
        // Relación Foreign Key: IdCompania ahora referencia a CompaniaNegocio.IdTenant
        builder.HasOne<CompaniaNegocio>()
            .WithMany()
            .HasForeignKey(e => e.IdCompania)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_JerarquiaZonas_CompaniaNegocios_IdTenant");

        // Relación recursiva (zona padre)
        builder.HasOne<JerarquiaZona>()
            .WithMany()
            .HasForeignKey(e => e.IdZonaPadre)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

