using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para la entidad CompaniaRol
/// </summary>
public class CompaniaRolMapeoConfigurador : IEntityTypeConfiguration<CompaniaRol>
{
    public void Configure(EntityTypeBuilder<CompaniaRol> builder)
    {
        // Nombre de tabla
        builder.ToTable("CompaniaRoles");

        // Clave primaria
        builder.HasKey(e => e.IdCompaniaRol);

        builder.Property(e => e.IdCompaniaRol)
            .HasColumnName("IdCompaniaRol")
            .IsRequired()
            .ValueGeneratedOnAdd();

        // Propiedades
        builder.Property(e => e.IdCompania)
            .HasColumnName("IdCompania")
            .IsRequired();

        builder.Property(e => e.IdRol)
            .HasColumnName("IdRol")
            .IsRequired();

        builder.Property(e => e.Activo)
            .HasColumnName("Activo")
            .IsRequired();

        builder.Property(e => e.FechaCreacion)
            .HasColumnName("FechaCreacion")
            .IsRequired();

        builder.Property(e => e.FechaModificacion)
            .HasColumnName("FechaModificacion")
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
            .IsRequired();

        builder.Property(e => e.UsuarioEliminacion)
            .HasColumnName("UsuarioEliminacion")
            .HasMaxLength(100);

        // Índices
        builder.HasIndex(e => new { e.IdCompania, e.IdRol })
            .IsUnique()
            .HasDatabaseName("IX_CompaniaRoles_IdCompania_IdRol");

        builder.HasIndex(e => e.IdCompania)
            .HasDatabaseName("IX_CompaniaRoles_IdCompania");

        builder.HasIndex(e => e.IdRol)
            .HasDatabaseName("IX_CompaniaRoles_IdRol");

        builder.HasIndex(e => e.Activo)
            .HasDatabaseName("IX_CompaniaRoles_Activo");
    }
}

