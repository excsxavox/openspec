using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using UsuarioEntidad = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Usuario;
using CompaniaNegocio = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.CompaniaNegocio;

namespace SaludSa.Usuarios.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para la entidad Usuario
/// </summary>
public class UsuarioMapeoConfigurador : IEntityTypeConfiguration<UsuarioEntidad>
{
    public void Configure(EntityTypeBuilder<UsuarioEntidad> builder)
    {
        // Nombre de tabla
        builder.ToTable("Usuarios");

        // Clave primaria
        builder.HasKey(u => u.IdUsuario);

        builder.Property(u => u.IdUsuario)
            .HasColumnName("IdUsuario")
            .IsRequired();

        // Propiedades
        builder.Property(u => u.Correo)
            .HasColumnName("Correo")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(u => u.Nombre)
            .HasColumnName("Nombre")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(u => u.Apellido)
            .HasColumnName("Apellido")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(u => u.Tipo)
            .HasColumnName("Tipo")
            .IsRequired()
            .HasConversion<int>();

        builder.Property(u => u.IdCompania)
            .HasColumnName("IdCompania")
            .IsRequired();

        // Relación Foreign Key: IdCompania ahora referencia a CompaniaNegocio.IdTenant
        builder.HasOne<CompaniaNegocio>()
            .WithMany()
            .HasForeignKey(u => u.IdCompania)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_Usuarios_CompaniaNegocios_IdTenant");

        builder.Property(u => u.IdAffinity)
            .HasColumnName("IdAffinity");

        builder.Property(u => u.Documento)
            .HasColumnName("Documento")
            .HasMaxLength(50);

        builder.Property(u => u.TipoIdentificacion)
            .HasColumnName("TipoIdentificacion");

        builder.Property(u => u.CodigoIdentificacion)
            .HasColumnName("CodigoIdentificacion")
            .HasMaxLength(50);

        builder.Property(u => u.NombreUsuario)
            .HasColumnName("NombreUsuario")
            .HasMaxLength(100);

        // Campos de auditoría (heredados de EntidadAuditable)
        builder.Property(u => u.Activo)
            .HasColumnName("Activo")
            .IsRequired();

        builder.Property(u => u.FechaCreacion)
            .HasColumnName("FechaCreacion")
            .IsRequired();

        builder.Property(u => u.FechaModificacion)
            .HasColumnName("FechaModificacion")
            .HasColumnType("datetime2")
            .HasConversion(
                new ValueConverter<DateTime, DateTime?>(
                    v => v, // Al escribir a BD: DateTime -> DateTime? (siempre tiene valor)
                    v => v ?? DateTime.MinValue)) // Al leer de BD: DateTime? -> DateTime (NULL -> MinValue)
            .IsRequired();

        builder.Property(u => u.FechaEliminacion)
            .HasColumnName("FechaEliminacion");

        builder.Property(u => u.UsuarioCreacion)
            .HasColumnName("UsuarioCreacion")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(u => u.UsuarioModificacion)
            .HasColumnName("UsuarioModificacion")
            .HasMaxLength(100)
            .IsRequired()
            .HasConversion(new ValueConverter<string, string?>(
                v => v == null || v == string.Empty ? null : v, // Al escribir a BD: string -> string? (vacío -> null)
                v => v ?? string.Empty)); // Al leer de BD: string? -> string (NULL -> vacío)

        builder.Property(u => u.UsuarioEliminacion)
            .HasColumnName("UsuarioEliminacion")
            .HasMaxLength(100);

        // Propiedades calculadas (ignorar)
        builder.Ignore(u => u.NombreCompleto);

        // Índices
        builder.HasIndex(u => u.IdCompania)
            .HasDatabaseName("IX_Usuarios_IdCompania");

        builder.HasIndex(u => u.Activo)
            .HasDatabaseName("IX_Usuarios_Activo");
    }
}
