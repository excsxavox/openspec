using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Perfil.Core.Dominio.Entidades;

namespace SaludSa.Perfil.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para la entidad Perfil
/// </summary>
public class PerfilMapeoConfigurador : IEntityTypeConfiguration<Core.Dominio.Entidades.Perfil>
{
    public void Configure(EntityTypeBuilder<Core.Dominio.Entidades.Perfil> builder)
    {
        builder.ToTable("Perfil");

        // Clave primaria
        builder.HasKey(p => p.IdPerfil);

        // Propiedades
        builder.Property(p => p.IdPerfil)
            .HasColumnName("IdPerfil")
            .IsRequired();

        builder.Property(p => p.CodigoPerfil)
            .HasColumnName("CodigoPerfil")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(p => p.NombrePerfil)
            .HasColumnName("NombrePerfil")
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(p => p.DescripcionPerfil)
            .HasColumnName("DescripcionPerfil")
            .HasMaxLength(500);

        builder.Property(p => p.IdAffinity)
            .HasColumnName("IdAffinity");

        builder.Property(p => p.IdCompania)
            .HasColumnName("IdCompania")
            .IsRequired();

        // NOTA: IdCompania ahora referencia a IdTenant de CompaniaNegocio (tabla CompaniaNegocios)
        // La FK se creará en la migración de base de datos ya que CompaniaNegocio está en otro microservicio
        // Constraint esperado: FK_Perfil_CompaniaNegocios_IdTenant

        // Campos de auditoría
        builder.Property(p => p.Activo)
            .HasColumnName("Activo")
            .IsRequired();

        builder.Property(p => p.FechaCreacion)
            .HasColumnName("FechaCreacion")
            .IsRequired();

        builder.Property(p => p.FechaModificacion)
            .HasColumnName("FechaModificacion")
            .IsRequired(false);

        builder.Property(p => p.FechaEliminacion)
            .HasColumnName("FechaEliminacion");

        builder.Property(p => p.UsuarioCreacion)
            .HasColumnName("UsuarioCreacion")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(p => p.UsuarioModificacion)
            .HasColumnName("UsuarioModificacion")
            .HasMaxLength(100)
            .IsRequired(false);

        builder.Property(p => p.UsuarioEliminacion)
            .HasColumnName("UsuarioEliminacion")
            .HasMaxLength(100);

        // Relaciones
        builder.HasMany(p => p.PerfilComponentesUI)
            .WithOne(pc => pc.Perfil)
            .HasForeignKey(pc => pc.IdPerfil)
            .OnDelete(DeleteBehavior.Restrict);

        // Índices
        builder.HasIndex(p => p.CodigoPerfil)
            .HasDatabaseName("IX_Perfil_CodigoPerfil");

        builder.HasIndex(p => p.Activo)
            .HasDatabaseName("IX_Perfil_Activo");

        builder.HasIndex(p => p.IdCompania)
            .HasDatabaseName("IX_Perfil_IdCompania");
    }
}

