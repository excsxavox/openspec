using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Entidades = SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;

namespace SaludSa.Catalogos.Infraestructura.Persistencia;

/// <summary>
/// Configuración de Entity Framework para Catalogo
/// </summary>
public class CatalogoConfiguracion : IEntityTypeConfiguration<Entidades.Catalogo>
{
    public void Configure(EntityTypeBuilder<Entidades.Catalogo> builder)
    {
        // Nombre de tabla y esquema
        builder.ToTable("Catalogo", "Sistema");

        // Clave primaria
        builder.HasKey(c => c.IdCatalogos);
        builder.Property(c => c.IdCatalogos)
            .HasColumnName("IdCatalogos")
            .IsRequired();

        // Propiedad IdCompania (heredada de EntidadAuditableConCompania)
        builder.Property(c => c.IdCompania)
            .HasColumnName("IdCompanias")
            .IsRequired();

        // Propiedades específicas
        builder.Property(c => c.Codigo)
            .HasColumnName("Codigo")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(c => c.Valor)
            .HasColumnName("Valor")
            .HasMaxLength(int.MaxValue)
            .IsRequired();

        // Campos de auditoría (heredados de EntidadAuditable)
        builder.Property(c => c.Activo)
            .HasColumnName("Activo")
            .IsRequired();

        builder.Property(c => c.FechaCreacion)
            .HasColumnName("FechaCreacion")
            .IsRequired();

        builder.Property(c => c.FechaModificacion)
            .HasColumnName("FechaModificacion")
            .IsRequired();

        builder.Property(c => c.FechaEliminacion)
            .HasColumnName("FechaEliminacion");

        builder.Property(c => c.UsuarioCreacion)
            .HasColumnName("UsuarioCreacion")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(c => c.UsuarioModificacion)
            .HasColumnName("UsuarioModificacion")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(c => c.UsuarioEliminacion)
            .HasColumnName("UsuarioEliminacion")
            .HasMaxLength(100);

        // Relaciones
        builder.HasMany(c => c.CatalogoDetalles)
            .WithOne(cd => cd.Catalogo)
            .HasForeignKey(cd => cd.IdCatalogos)
            .OnDelete(DeleteBehavior.Restrict);

        // Índices
        builder.HasIndex(c => c.Codigo)
            .IsUnique()
            .HasDatabaseName("UK_Catalogo_Codigo");

        builder.HasIndex(c => c.IdCompania)
            .HasDatabaseName("IX_Catalogo_IdCompania");
    }
}

