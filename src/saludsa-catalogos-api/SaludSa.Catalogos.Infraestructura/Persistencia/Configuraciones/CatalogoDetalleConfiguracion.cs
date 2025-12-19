using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;

namespace SaludSa.Catalogos.Infraestructura.Persistencia;

/// <summary>
/// Configuración de Entity Framework para CatalogoDetalle
/// </summary>
public class CatalogoDetalleConfiguracion : IEntityTypeConfiguration<CatalogoDetalle>
{
    public void Configure(EntityTypeBuilder<CatalogoDetalle> builder)
    {
        // Nombre de tabla y esquema
        builder.ToTable("DETAIL_CATALOGS", "CATALOG");

        // Clave primaria
        builder.HasKey(cd => cd.IdCatalogoDetalle);
        builder.Property(cd => cd.IdCatalogoDetalle)
            .HasColumnName("idDetailCatalog")
            .IsRequired();

        // Propiedades
        builder.Property(cd => cd.IdCatalogoMaestro)
            .HasColumnName("idMasterCatalog")
            .IsRequired();

        builder.Property(cd => cd.IdEmpresa)
            .HasColumnName("idEnterprise")
            .IsRequired();

        builder.Property(cd => cd.Nivel)
            .HasColumnName("level")
            .IsRequired();

        builder.Property(cd => cd.CodigoDetalle)
            .HasColumnName("name")
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(cd => cd.Valor)
            .HasColumnName("value")
            .HasMaxLength(int.MaxValue)
            .IsRequired();

        builder.Property(cd => cd.OrdenNivel)
            .HasColumnName("orderLevel")
            .IsRequired();

        builder.Property(cd => cd.OrdenRelacion)
            .HasColumnName("relationOrder")
            .IsRequired();

        builder.Property(cd => cd.EstaActivo)
            .HasColumnName("isActive")
            .IsRequired();

        builder.Property(cd => cd.FechaCreacion)
            .HasColumnName("createdAt")
            .IsRequired();

        builder.Property(cd => cd.FechaActualizacion)
            .HasColumnName("updateAt")
            .IsRequired();

        builder.Property(cd => cd.FechaEliminacion)
            .HasColumnName("deleteAt")
            .IsRequired();

        // Relaciones (ya configurada en CatalogoMaestro)
        // builder.HasOne(cd => cd.CatalogoMaestro)
        //     .WithMany(cm => cm.Detalles)
        //     .HasForeignKey(cd => cd.IdCatalogoMaestro);

        // Índices
        builder.HasIndex(cd => cd.IdCatalogoMaestro)
            .HasDatabaseName("IX_DetailCatalogs_IdCatalogoMaestro");

        builder.HasIndex(cd => new { cd.IdCatalogoMaestro, cd.Nivel })
            .HasDatabaseName("IX_DetailCatalogs_IdCatalogoMaestro_Nivel");

        builder.HasIndex(cd => cd.IdEmpresa)
            .HasDatabaseName("IX_DetailCatalogs_IdEmpresa");
    }
}

