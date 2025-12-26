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
        builder.ToTable("DETALLES", "CATALOGOS");

        // Clave primaria
        builder.HasKey(cd => cd.IdCatalogoDetalle);
        builder.Property(cd => cd.IdCatalogoDetalle)
            .HasColumnName("IdCatalogoDetalle")
            .IsRequired();

        // Propiedades
        builder.Property(cd => cd.IdCatalogoMaestro)
            .HasColumnName("IdCatalogoMaestro")
            .IsRequired();

        builder.Property(cd => cd.IdEmpresa)
            .HasColumnName("IdEmpresa")
            .IsRequired(false); // Nullable para catálogos globales

        builder.Property(cd => cd.Nivel)
            .HasColumnName("Nivel")
            .IsRequired();

        builder.Property(cd => cd.CodigoDetalle)
            .HasColumnName("CodigoDetalle")
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(cd => cd.Valor)
            .HasColumnName("Valor")
            .HasMaxLength(int.MaxValue)
            .IsRequired();

        builder.Property(cd => cd.OrdenNivel)
            .HasColumnName("OrdenNivel")
            .IsRequired();

        builder.Property(cd => cd.OrdenRelacion)
            .HasColumnName("OrdenRelacion")
            .IsRequired();

        builder.Property(cd => cd.EstaActivo)
            .HasColumnName("Activo")
            .IsRequired();

        builder.Property(cd => cd.FechaCreacion)
            .HasColumnName("FechaCreacion")
            .IsRequired();

        builder.Property(cd => cd.FechaActualizacion)
            .HasColumnName("FechaActualizacion")
            .IsRequired();

        builder.Property(cd => cd.FechaEliminacion)
            .HasColumnName("FechaEliminacion")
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

