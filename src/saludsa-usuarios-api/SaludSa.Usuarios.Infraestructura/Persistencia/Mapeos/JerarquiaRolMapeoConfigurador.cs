using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para la entidad JerarquiaRol
/// </summary>
public class JerarquiaRolMapeoConfigurador : IEntityTypeConfiguration<JerarquiaRol>
{
    public void Configure(EntityTypeBuilder<JerarquiaRol> builder)
    {
        // Nombre de tabla
        builder.ToTable("JerarquiaRoles");

        // Clave primaria
        builder.HasKey(e => e.IdRol);

        builder.Property(e => e.IdRol)
            .HasColumnName("IdRol")
            .IsRequired();

        // Propiedades
        builder.Property(e => e.IdCompania)
            .HasColumnName("IdCompania")
            .IsRequired();

        builder.Property(e => e.IdRolPadre)
            .HasColumnName("IdRolPadre");

        builder.Property(e => e.CodigoRol)
            .HasColumnName("CodigoRol")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(e => e.NombreRol)
            .HasColumnName("NombreRol")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(e => e.RutaRol)
            .HasColumnName("RutaRol")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(e => e.Nivel)
            .HasColumnName("Nivel")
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
        builder.HasIndex(e => e.CodigoRol)
            .IsUnique()
            .HasDatabaseName("IX_JerarquiaRoles_CodigoRol");

        builder.HasIndex(e => e.IdCompania)
            .HasDatabaseName("IX_JerarquiaRoles_IdCompania");

        builder.HasIndex(e => e.IdRolPadre)
            .HasDatabaseName("IX_JerarquiaRoles_IdRolPadre");

        builder.HasIndex(e => e.Activo)
            .HasDatabaseName("IX_JerarquiaRoles_Activo");

        // Relación recursiva (rol padre)
        builder.HasOne<JerarquiaRol>()
            .WithMany()
            .HasForeignKey(e => e.IdRolPadre)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

