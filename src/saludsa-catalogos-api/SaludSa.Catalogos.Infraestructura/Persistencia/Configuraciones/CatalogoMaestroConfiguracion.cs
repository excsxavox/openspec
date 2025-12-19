using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;

namespace SaludSa.Catalogos.Infraestructura.Persistencia;

/// <summary>
/// Configuración de Entity Framework para CatalogoMaestro
/// </summary>
public class CatalogoMaestroConfiguracion : IEntityTypeConfiguration<CatalogoMaestro>
{
    public void Configure(EntityTypeBuilder<CatalogoMaestro> builder)
    {
        // Nombre de tabla y esquema
        builder.ToTable("MASTER_CATALOGS", "CATALOG");

        // Clave primaria
        builder.HasKey(cm => cm.IdCatalogoMaestro);
        builder.Property(cm => cm.IdCatalogoMaestro)
            .HasColumnName("idMasterCatalog")
            .IsRequired();

        // Propiedades
        builder.Property(cm => cm.IdEmpresa)
            .HasColumnName("idEnterprise")
            .IsRequired();

        builder.Property(cm => cm.Codigo)
            .HasColumnName("name")
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(cm => cm.Valor)
            .HasColumnName("value")
            .HasMaxLength(int.MaxValue)
            .IsRequired();

        builder.Property(cm => cm.OrdenNivel)
            .HasColumnName("orderLevel")
            .IsRequired();

        builder.Property(cm => cm.EstaActivo)
            .HasColumnName("isActive")
            .IsRequired();

        builder.Property(cm => cm.FechaCreacion)
            .HasColumnName("createdAt")
            .IsRequired();

        builder.Property(cm => cm.FechaActualizacion)
            .HasColumnName("updateAt")
            .IsRequired();

        builder.Property(cm => cm.FechaEliminacion)
            .HasColumnName("deleteAt")
            .IsRequired();

        // Relaciones
        builder.HasMany(cm => cm.Detalles)
            .WithOne(cd => cd.CatalogoMaestro)
            .HasForeignKey(cd => cd.IdCatalogoMaestro)
            .OnDelete(DeleteBehavior.Restrict);

        // Índices
        builder.HasIndex(cm => new { cm.Codigo, cm.IdEmpresa })
            .HasDatabaseName("IX_MasterCatalogs_Codigo_IdEmpresa");

        builder.HasIndex(cm => cm.IdEmpresa)
            .HasDatabaseName("IX_MasterCatalogs_IdEmpresa");
    }
}

