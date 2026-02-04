using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Perfil.Core.Dominio.Entidades;

namespace SaludSa.Perfil.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para la entidad PerfilUsuario
/// </summary>
public class UsuarioPerfilMapeoConfigurador : IEntityTypeConfiguration<PerfilUsuario>
{
    public void Configure(EntityTypeBuilder<PerfilUsuario> builder)
    {
        builder.ToTable("PerfilUsuario");

        // Clave primaria
        builder.HasKey(up => up.IdUsuarioPerfil);

        // Propiedades
        builder.Property(up => up.IdUsuarioPerfil)
            .HasColumnName("IdUsuarioPerfil")
            .IsRequired();

        builder.Property(up => up.IdUsuario)
            .HasColumnName("IdUsuario")
            .IsRequired();

        builder.Property(up => up.IdPerfil)
            .HasColumnName("IdPerfil")
            .IsRequired();

        builder.Property(up => up.IdCompania)
            .HasColumnName("IdCompania")
            .IsRequired();

        builder.Property(up => up.FechaAsignacion)
            .HasColumnName("FechaAsignacion")
            .IsRequired();

        builder.Property(up => up.VigenteDesde)
            .HasColumnName("VigenteDesde")
            .IsRequired();

        builder.Property(up => up.VigenteHasta)
            .HasColumnName("VigenteHasta");

        // Campos de auditoría
        builder.Property(up => up.Activo)
            .HasColumnName("Activo")
            .IsRequired();

        builder.Property(up => up.FechaCreacion)
            .HasColumnName("FechaCreacion")
            .IsRequired();

        builder.Property(up => up.FechaModificacion)
            .HasColumnName("FechaModificacion")
            .IsRequired(false);

        builder.Property(up => up.FechaEliminacion)
            .HasColumnName("FechaEliminacion");

        builder.Property(up => up.UsuarioCreacion)
            .HasColumnName("UsuarioCreacion")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(up => up.UsuarioModificacion)
            .HasColumnName("UsuarioModificacion")
            .HasMaxLength(100)
            .IsRequired(false);

        builder.Property(up => up.UsuarioEliminacion)
            .HasColumnName("UsuarioEliminacion")
            .HasMaxLength(100);

        // Relaciones
        builder.HasOne(up => up.Perfil)
            .WithMany()
            .HasForeignKey(up => up.IdPerfil)
            .OnDelete(DeleteBehavior.Restrict);

        // Índices
        builder.HasIndex(up => up.IdUsuario)
            .HasDatabaseName("IX_UsuarioPerfil_IdUsuario");

        builder.HasIndex(up => up.IdPerfil)
            .HasDatabaseName("IX_UsuarioPerfil_IdPerfil");

        builder.HasIndex(up => up.IdCompania)
            .HasDatabaseName("IX_UsuarioPerfil_IdCompania");

        builder.HasIndex(up => new { up.IdUsuario, up.Activo })
            .HasDatabaseName("IX_UsuarioPerfil_Usuario_Activo");

        builder.HasIndex(up => new { up.VigenteDesde, up.VigenteHasta })
            .HasDatabaseName("IX_UsuarioPerfil_Vigencia");
    }
}

