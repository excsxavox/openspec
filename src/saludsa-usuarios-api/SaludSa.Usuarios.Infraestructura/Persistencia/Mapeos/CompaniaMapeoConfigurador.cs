using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para la entidad Compania
/// </summary>
public class CompaniaMapeoConfigurador : IEntityTypeConfiguration<Compania>
{
    public void Configure(EntityTypeBuilder<Compania> builder)
    {
        // Nombre de tabla
        builder.ToTable("Companias");

        // Clave primaria
        builder.HasKey(e => e.IdCompania);

        builder.Property(e => e.IdCompania)
            .HasColumnName("IdCompania")
            .IsRequired();

        // Propiedades
        builder.Property(e => e.CodigoCompania)
            .HasColumnName("CodigoCompania")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(e => e.RazonSocial)
            .HasColumnName("RazonSocial")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(e => e.TipoCompania)
            .HasColumnName("TipoCompania")
            .IsRequired()
            .HasConversion<int>();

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
        builder.HasIndex(e => e.CodigoCompania)
            .IsUnique()
            .HasDatabaseName("IX_Companias_CodigoCompania");

        builder.HasIndex(e => e.Activo)
            .HasDatabaseName("IX_Companias_Activo");
    }
}

