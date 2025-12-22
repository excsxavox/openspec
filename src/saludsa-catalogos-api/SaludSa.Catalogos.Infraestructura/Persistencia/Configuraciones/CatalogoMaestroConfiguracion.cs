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
        builder.ToTable("MAESTROS", "CATALOGOS");

        // Clave primaria
        builder.HasKey(cm => cm.IdCatalogoMaestro);
        builder.Property(cm => cm.IdCatalogoMaestro)
            .HasColumnName("IdCatalogoMaestro")
            .IsRequired();

        // Propiedades
        builder.Property(cm => cm.IdEmpresa)
            .HasColumnName("IdEmpresa")
            .IsRequired(false); // Nullable para catálogos globales

        builder.Property(cm => cm.Codigo)
            .HasColumnName("Codigo")
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(cm => cm.Valor)
            .HasColumnName("Valor")
            .HasMaxLength(int.MaxValue)
            .IsRequired();

        builder.Property(cm => cm.OrdenNivel)
            .HasColumnName("OrdenNivel")
            .IsRequired();

        builder.Property(cm => cm.EstaActivo)
            .HasColumnName("Activo")
            .IsRequired();

        builder.Property(cm => cm.FechaCreacion)
            .HasColumnName("FechaCreacion")
            .IsRequired();

        builder.Property(cm => cm.FechaActualizacion)
            .HasColumnName("FechaActualizacion")
            .IsRequired();

        builder.Property(cm => cm.FechaEliminacion)
            .HasColumnName("FechaEliminacion")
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

