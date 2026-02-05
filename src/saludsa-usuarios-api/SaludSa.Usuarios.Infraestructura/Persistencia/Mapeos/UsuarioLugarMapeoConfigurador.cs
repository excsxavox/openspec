using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using UsuarioEntidad = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Usuario;
using Lugar = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Lugar;
using UsuarioLugar = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.UsuarioLugar;

namespace SaludSa.Usuarios.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para la entidad UsuarioLugar
/// </summary>
public class UsuarioLugarMapeoConfigurador : IEntityTypeConfiguration<UsuarioLugar>
{
    public void Configure(EntityTypeBuilder<UsuarioLugar> builder)
    {
        // Nombre de tabla
        builder.ToTable("UsuarioLugares");

        // Clave primaria
        builder.HasKey(e => e.IdUsuarioLugar);

        builder.Property(e => e.IdUsuarioLugar)
            .HasColumnName("IdUsuarioLugar")
            .IsRequired();

        // Propiedades
        builder.Property(e => e.IdUsuario)
            .HasColumnName("IdUsuario")
            .IsRequired();

        builder.Property(e => e.IdLugar)
            .HasColumnName("IdLugar")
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
        builder.HasIndex(e => new { e.IdUsuario, e.IdLugar })
            .IsUnique()
            .HasDatabaseName("IX_UsuarioLugares_IdUsuario_IdLugar");

        builder.HasIndex(e => e.IdUsuario)
            .HasDatabaseName("IX_UsuarioLugares_IdUsuario");

        builder.HasIndex(e => e.IdLugar)
            .HasDatabaseName("IX_UsuarioLugares_IdLugar");

        builder.HasIndex(e => e.Activo)
            .HasDatabaseName("IX_UsuarioLugares_Activo");

        // Relaciones
        builder.HasOne<UsuarioEntidad>()
            .WithMany()
            .HasForeignKey(e => e.IdUsuario)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Lugar>()
            .WithMany()
            .HasForeignKey(e => e.IdLugar)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

