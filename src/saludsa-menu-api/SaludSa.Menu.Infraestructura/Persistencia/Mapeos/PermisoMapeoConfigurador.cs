using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Menu.Core.Dominio.Entidades;

namespace SaludSa.Menu.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para la entidad Permiso
/// </summary>
public class PermisoMapeoConfigurador : IEntityTypeConfiguration<Permiso>
{
    /// <summary>
    /// Configura el mapeo de la entidad Permiso a la tabla Permiso
    /// </summary>
    /// <param name="builder">Constructor de configuración de la entidad</param>
    public void Configure(EntityTypeBuilder<Permiso> builder)
    {
        builder.ToTable("Permiso");

        // Clave primaria
        builder.HasKey(p => p.IdPermiso);

        // Propiedades
        builder.Property(p => p.IdPermiso)
            .HasColumnName("IdPermiso")
            .IsRequired();

        builder.Property(p => p.CodigoRecurso)
            .HasColumnName("CodigoRecurso")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(p => p.NombreRecurso)
            .HasColumnName("NombreRecurso")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(p => p.CodigoAccion)
            .HasColumnName("CodigoAccion")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(p => p.NombreAccion)
            .HasColumnName("NombreAccion")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(p => p.API)
            .HasColumnName("API")
            .HasMaxLength(200);

        builder.Property(p => p.DescripcionPermiso)
            .HasColumnName("DescripcionPermiso")
            .HasMaxLength(500);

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
        builder.HasMany(p => p.ComponenteUiPermisos)
            .WithOne(cup => cup.Permiso)
            .HasForeignKey(cup => cup.IdPermiso)
            .OnDelete(DeleteBehavior.Restrict);

        // Índices
        builder.HasIndex(p => new { p.CodigoRecurso, p.CodigoAccion })
            .IsUnique()
            .HasDatabaseName("IX_Permiso_Recurso_Accion");

        builder.HasIndex(p => p.CodigoRecurso)
            .HasDatabaseName("IX_Permiso_CodigoRecurso");

        builder.HasIndex(p => p.Activo)
            .HasDatabaseName("IX_Permiso_Activo");
    }
}

