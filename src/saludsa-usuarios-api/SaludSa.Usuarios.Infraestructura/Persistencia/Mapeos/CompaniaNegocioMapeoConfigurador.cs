using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para la entidad CompaniaNegocio
/// </summary>
public class CompaniaNegocioMapeoConfigurador : IEntityTypeConfiguration<CompaniaNegocio>
{
    public void Configure(EntityTypeBuilder<CompaniaNegocio> builder)
    {
        // Nombre de tabla
        builder.ToTable("CompaniaNegocios");

        // Clave primaria
        builder.HasKey(e => e.IdTenant);

        builder.Property(e => e.IdTenant)
            .HasColumnName("IdTenant")
            .IsRequired();

        // Propiedades
        builder.Property(e => e.IdCompania)
            .HasColumnName("IdCompania")
            .IsRequired();

        builder.Property(e => e.IdCompaniaRelacionada)
            .HasColumnName("IdCompaniaRelacionada");

        builder.Property(e => e.IdCodigoRol)
            .HasColumnName("IdCodigoRol")
            .IsRequired();

        builder.Property(e => e.CodigoRol)
            .HasColumnName("CodigoRol")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(e => e.NombreRol)
            .HasColumnName("NombreRol")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(e => e.IdAffinity)
            .HasColumnName("IdAffinity");

        // Campos de auditoría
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

        // Relaciones Foreign Key
        builder.HasOne<Compania>()
            .WithMany()
            .HasForeignKey(e => e.IdCompania)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_CompaniaNegocios_Companias_IdCompania");

        // IdCompaniaRelacionada ahora referencia a IdTenant de otra CompaniaNegocio (self-reference)
        builder.HasOne<CompaniaNegocio>()
            .WithMany()
            .HasForeignKey(e => e.IdCompaniaRelacionada)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_CompaniaNegocios_CompaniaNegocios_IdCompaniaRelacionada")
            .HasPrincipalKey(e => e.IdTenant);

        // NOTA: IdCodigoRol NO tiene relación FK, es solo un campo Guid sin referencia externa

        // Índices
        builder.HasIndex(e => e.IdCompania)
            .HasDatabaseName("IX_CompaniaNegocios_IdCompania");

        builder.HasIndex(e => e.IdCompaniaRelacionada)
            .HasDatabaseName("IX_CompaniaNegocios_IdCompaniaRelacionada");

        builder.HasIndex(e => e.IdCodigoRol)
            .HasDatabaseName("IX_CompaniaNegocios_IdCodigoRol");

        builder.HasIndex(e => e.Activo)
            .HasDatabaseName("IX_CompaniaNegocios_Activo");

        // Índice único compuesto para evitar duplicados (sin compañía relacionada)
        builder.HasIndex(e => new { e.IdCompania, e.IdCodigoRol })
            .IsUnique()
            .HasFilter("[IdCompaniaRelacionada] IS NULL")
            .HasDatabaseName("IX_CompaniaNegocios_IdCompania_IdCodigoRol_Unique");

        // Índice único compuesto para evitar duplicados (con compañía relacionada)
        builder.HasIndex(e => new { e.IdCompania, e.IdCompaniaRelacionada, e.IdCodigoRol })
            .IsUnique()
            .HasFilter("[IdCompaniaRelacionada] IS NOT NULL")
            .HasDatabaseName("IX_CompaniaNegocios_IdCompania_IdCompaniaRelacionada_IdCodigoRol_Unique");
    }
}
