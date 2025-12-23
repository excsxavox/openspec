using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Perfil.Core.Dominio.Entidades;

namespace SaludSa.Perfil.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para la entidad PerfilPermiso
/// </summary>
public class PerfilPermisoMapeoConfigurador : IEntityTypeConfiguration<PerfilPermiso>
{
    public void Configure(EntityTypeBuilder<PerfilPermiso> builder)
    {
        builder.ToTable("PerfilPermisos");

        // Clave primaria
        builder.HasKey(pp => pp.IdPerfilPermiso);

        // Propiedades
        builder.Property(pp => pp.IdPerfilPermiso)
            .HasColumnName("IdPerfilPermiso")
            .IsRequired()
            .ValueGeneratedOnAdd();

        builder.Property(pp => pp.IdPerfil)
            .HasColumnName("IdPerfil")
            .IsRequired();

        builder.Property(pp => pp.IdPermiso)
            .HasColumnName("IdPermiso")
            .IsRequired();

        builder.Property(pp => pp.Permitido)
            .HasColumnName("Permitido")
            .IsRequired();

        // Campos de auditoría
        builder.Property(pp => pp.Activo)
            .HasColumnName("Activo")
            .IsRequired();

        builder.Property(pp => pp.FechaCreacion)
            .HasColumnName("FechaCreacion")
            .IsRequired();

        builder.Property(pp => pp.FechaModificacion)
            .HasColumnName("FechaModificacion")
            .IsRequired();

        builder.Property(pp => pp.FechaEliminacion)
            .HasColumnName("FechaEliminacion");

        builder.Property(pp => pp.UsuarioCreacion)
            .HasColumnName("UsuarioCreacion")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(pp => pp.UsuarioModificacion)
            .HasColumnName("UsuarioModificacion")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(pp => pp.UsuarioEliminacion)
            .HasColumnName("UsuarioEliminacion")
            .HasMaxLength(100);

        // Relaciones
        builder.HasOne(pp => pp.Perfil)
            .WithMany(p => p.PerfilPermisos)
            .HasForeignKey(pp => pp.IdPerfil)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(pp => pp.Permiso)
            .WithMany(p => p.PerfilPermisos)
            .HasForeignKey(pp => pp.IdPermiso)
            .OnDelete(DeleteBehavior.Restrict);

        // Índices
        builder.HasIndex(pp => new { pp.IdPerfil, pp.IdPermiso })
            .IsUnique()
            .HasDatabaseName("IX_PerfilPermisos_Perfil_Permiso");

        builder.HasIndex(pp => pp.IdPerfil)
            .HasDatabaseName("IX_PerfilPermisos_IdPerfil");

        builder.HasIndex(pp => pp.IdPermiso)
            .HasDatabaseName("IX_PerfilPermisos_IdPermiso");

        builder.HasIndex(pp => pp.Activo)
            .HasDatabaseName("IX_PerfilPermisos_Activo");
    }
}

