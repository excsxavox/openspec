using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Compartido.Infraestructura.Persistencia;
using SaludSa.Nexsa.Core.Dominio.Entidades;

namespace SaludSa.Nexsa.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para la entidad Producto.
/// </summary>
public class ProductoMapeoConfigurador : IEntityTypeConfiguration<Producto>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Producto> builder)
    {
        builder.ToTable("Productos", "Nexsa");

        builder.HasKey(p => p.IdProducto);

        builder.Property(p => p.IdProducto)
            .HasColumnName("IdProducto")
            .IsRequired();

        builder.Property(p => p.Nombre)
            .HasColumnName("Nombre")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(p => p.Codigo)
            .HasColumnName("Codigo")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(p => p.Descripcion)
            .HasColumnName("Descripcion")
            .HasColumnType("NVARCHAR(MAX)");

        builder.Property(p => p.Precio)
            .HasColumnName("Precio")
            .HasPrecision(18, 2)
            .IsRequired();

        builder.ConfigureAuditoria();
    }
}
