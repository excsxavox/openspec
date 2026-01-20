using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones;

// Configuración comentada temporalmente - tabla Ventas.MetodosPago fue eliminada
// Ahora se maneja a través de Clientes.MetodosPago
public class MetodoPagoConfiguration : IEntityTypeConfiguration<MetodoPago>
{
    public void Configure(EntityTypeBuilder<MetodoPago> builder)
    {
        // Configuración completamente comentada - tabla Ventas.MetodosPago fue eliminada
        // Ahora se maneja a través de Clientes.MetodosPago
        // Esta configuración se mantiene comentada hasta que se refactorice el código
        
        // builder.ToTable("MetodosPago", "Ventas");
        // builder.HasKey(mp => mp.IdMetodosPago);
        // builder.Property(mp => mp.IdVentas).IsRequired();
        // builder.Property(mp => mp.IdCatTipoMetodoPago).HasMaxLength(100).IsRequired();
        // builder.Property(mp => mp.InformacionMetodoPago).IsRequired().HasColumnType("nvarchar(max)");
        // builder.Property(mp => mp.Observaciones).HasMaxLength(1000);
        // builder.Property(mp => mp.Activo).IsRequired().HasDefaultValue(true);
        // builder.Property(mp => mp.FechaCreacion).IsRequired();
        // builder.Property(mp => mp.UsuarioCreacion).HasMaxLength(100).IsRequired();
        // builder.Property(mp => mp.UsuarioModificacion).HasMaxLength(100);
        // builder.Property(mp => mp.UsuarioEliminacion).HasMaxLength(100);
        // builder.HasOne(mp => mp.Venta).WithMany(v => v.MetodosPago).HasForeignKey(mp => mp.IdVentas).OnDelete(DeleteBehavior.Restrict);
    }
}
