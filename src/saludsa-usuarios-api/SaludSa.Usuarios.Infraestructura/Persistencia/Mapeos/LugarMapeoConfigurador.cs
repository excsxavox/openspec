using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para la entidad Lugar
/// </summary>
public class LugarMapeoConfigurador : IEntityTypeConfiguration<Lugar>
{
    public void Configure(EntityTypeBuilder<Lugar> builder)
    {
        // Nombre de tabla
        builder.ToTable("Lugares");

        // Clave primaria
        builder.HasKey(e => e.IdLugar);

        builder.Property(e => e.IdLugar)
            .HasColumnName("IdLugar")
            .IsRequired();

        // Propiedades
        builder.Property(e => e.IdCompania)
            .HasColumnName("IdCompania")
            .IsRequired();

        builder.Property(e => e.IdAffinity)
            .HasColumnName("IdAffinity");

        builder.Property(e => e.IdZona)
            .HasColumnName("IdZona")
            .IsRequired();

        builder.Property(e => e.IdLugarPadre)
            .HasColumnName("IdLugarPadre");

        builder.Property(e => e.CodigoLugar)
            .HasColumnName("CodigoLugar")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(e => e.NombreLugar)
            .HasColumnName("NombreLugar")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(e => e.Activo)
            .HasColumnName("Activo")
            .IsRequired();

        builder.Property(e => e.FechaCreacion)
            .HasColumnName("FechaCreacion")
            .IsRequired();

        builder.Property(e => e.FechaModificacion)
            .HasColumnName("FechaModificacion")
            .IsRequired(false);

        builder.Property(e => e.FechaEliminacion)
            .HasColumnName("FechaEliminacion");

        builder.Property(e => e.UsuarioCreacion)
            .HasColumnName("UsuarioCreacion")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(e => e.UsuarioModificacion)
            .HasColumnName("UsuarioModificacion")
            .HasMaxLength(100)
            .IsRequired(false);

        builder.Property(e => e.UsuarioEliminacion)
            .HasColumnName("UsuarioEliminacion")
            .HasMaxLength(100);

        // Índices
        builder.HasIndex(e => e.IdCompania)
            .HasDatabaseName("IX_Lugares_IdCompania");

        builder.HasIndex(e => e.IdZona)
            .HasDatabaseName("IX_Lugares_IdZona");

        builder.HasIndex(e => e.IdLugarPadre)
            .HasDatabaseName("IX_Lugares_IdLugarPadre");

        builder.HasIndex(e => e.CodigoLugar)
            .HasDatabaseName("IX_Lugares_CodigoLugar");

        builder.HasIndex(e => e.Activo)
            .HasDatabaseName("IX_Lugares_Activo");

        // Relaciones
        // Relación Foreign Key: IdCompania ahora referencia a CompaniaNegocio.IdTenant
        builder.HasOne<CompaniaNegocio>()
            .WithMany()
            .HasForeignKey(e => e.IdCompania)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_Lugares_CompaniaNegocios_IdTenant");

        builder.HasOne<JerarquiaZona>()
            .WithMany()
            .HasForeignKey(e => e.IdZona)
            .OnDelete(DeleteBehavior.Restrict);

        // Relación recursiva (lugar padre)
        builder.HasOne<Lugar>()
            .WithMany()
            .HasForeignKey(e => e.IdLugarPadre)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

