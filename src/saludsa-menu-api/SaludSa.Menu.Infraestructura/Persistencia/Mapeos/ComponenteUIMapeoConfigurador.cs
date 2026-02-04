using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Menu.Core.Dominio.Entidades;

namespace SaludSa.Menu.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para la entidad ComponenteUI
/// </summary>
public class ComponenteUIMapeoConfigurador : IEntityTypeConfiguration<ComponenteUI>
{
    /// <summary>
    /// Configura el mapeo de la entidad ComponenteUI a la tabla ComponentesUI
    /// </summary>
    /// <param name="builder">Constructor de configuración de la entidad</param>
    public void Configure(EntityTypeBuilder<ComponenteUI> builder)
    {
        builder.ToTable("ComponentesUI");

        // Clave primaria
        builder.HasKey(c => c.IdComponenteUI);

        // Propiedades
        builder.Property(c => c.IdComponenteUI)
            .HasColumnName("IdComponenteUI")
            .IsRequired();

        builder.Property(c => c.IdComponentePadre)
            .HasColumnName("IdComponentePadre");

        builder.Property(c => c.CodigoComponente)
            .HasColumnName("CodigoComponente")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(c => c.NombreComponente)
            .HasColumnName("NombreComponente")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(c => c.Ruta)
            .HasColumnName("Ruta")
            .HasMaxLength(500);

        builder.Property(c => c.Icono)
            .HasColumnName("Icono")
            .HasMaxLength(100);

        builder.Property(c => c.Orden)
            .HasColumnName("Orden")
            .IsRequired();

        builder.Property(c => c.EsVisible)
            .HasColumnName("EsVisible")
            .IsRequired();

        // Campos de auditoría (de EntidadAuditable)
        builder.Property(c => c.Activo)
            .HasColumnName("Activo")
            .IsRequired();

        builder.Property(c => c.FechaCreacion)
            .HasColumnName("FechaCreacion")
            .IsRequired();

        builder.Property(c => c.FechaModificacion)
            .HasColumnName("FechaModificacion")
            .IsRequired(false);

        builder.Property(c => c.FechaEliminacion)
            .HasColumnName("FechaEliminacion");

        builder.Property(c => c.UsuarioCreacion)
            .HasColumnName("UsuarioCreacion")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(c => c.UsuarioModificacion)
            .HasColumnName("UsuarioModificacion")
            .HasMaxLength(100)
            .IsRequired(false);

        builder.Property(c => c.UsuarioEliminacion)
            .HasColumnName("UsuarioEliminacion")
            .HasMaxLength(100);

        // Relaciones
        builder.HasOne(c => c.ComponentePadre)
            .WithMany(c => c.ComponentesHijos)
            .HasForeignKey(c => c.IdComponentePadre)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(c => c.ComponenteUiPermisos)
            .WithOne(cup => cup.ComponenteUI)
            .HasForeignKey(cup => cup.IdComponenteUI)
            .OnDelete(DeleteBehavior.Restrict);

        // Índices
        builder.HasIndex(c => c.CodigoComponente)
            .IsUnique()
            .HasDatabaseName("IX_ComponentesUI_CodigoComponente");

        builder.HasIndex(c => c.IdComponentePadre)
            .HasDatabaseName("IX_ComponentesUI_IdComponentePadre");

        builder.HasIndex(c => c.Activo)
            .HasDatabaseName("IX_ComponentesUI_Activo");

        builder.HasIndex(c => c.EsVisible)
            .HasDatabaseName("IX_ComponentesUI_EsVisible");

        builder.HasIndex(c => c.Orden)
            .HasDatabaseName("IX_ComponentesUI_Orden");
    }
}

