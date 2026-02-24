using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Compartido.Infraestructura.Persistencia;
using SaludSa.Nexsa.Core.Dominio.Entidades;

namespace SaludSa.Nexsa.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para la entidad Transaccion.
/// </summary>
public class TransaccionMapeoConfigurador : IEntityTypeConfiguration<Transaccion>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Transaccion> builder)
    {
        builder.ToTable("Transacciones", "Nexsa");

        builder.HasKey(t => t.IdTransaccion);

        builder.Property(t => t.IdTransaccion)
            .HasColumnName("IdTransaccion")
            .IsRequired();

        builder.Property(t => t.IdProducto)
            .HasColumnName("IdProducto")
            .IsRequired();

        builder.Property(t => t.Monto)
            .HasColumnName("Monto")
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(t => t.FechaTransaccion)
            .HasColumnName("FechaTransaccion")
            .HasColumnType("datetime2")
            .IsRequired();

        builder.Property(t => t.Descripcion)
            .HasColumnName("Descripcion")
            .HasColumnType("NVARCHAR(MAX)");

        builder.Property(t => t.Estado)
            .HasColumnName("Estado")
            .HasMaxLength(50)
            .IsRequired();

        builder.HasOne(t => t.Producto)
            .WithMany()
            .HasForeignKey(t => t.IdProducto)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ConfigureAuditoria();
    }
}
