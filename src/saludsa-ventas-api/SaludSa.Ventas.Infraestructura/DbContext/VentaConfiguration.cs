using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Infraestructura.Persistencia;

public class VentaConfiguration : IEntityTypeConfiguration<Venta>
{
    public void Configure(EntityTypeBuilder<Venta> builder)
    {
        builder.ToTable("Ventas", "Ventas");

        builder.HasKey(v => v.IdVentas);

        builder.Property(v => v.IdCompania)
               .IsRequired();

        builder.Property(v => v.IdCatClienteTipoContratante)
               .IsRequired();

        builder.Property(v => v.IdCatPersonaTipoTitular)
               .IsRequired();

        builder.Property(v => v.IdCatPersonaTipoFacturacion)
               .IsRequired();

        builder.Property(v => v.Monto)
               .HasPrecision(18, 2)
               .IsRequired();

        builder.Property(v => v.Activo)
               .IsRequired()
               .HasDefaultValue(true);

        builder.Property(v => v.FechaCreacion)
               .IsRequired();

        builder.Property(v => v.UsuarioCreacion)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(v => v.UsuarioModificacion)
               .HasMaxLength(100);

        builder.Property(v => v.UsuarioEliminacion)
               .HasMaxLength(100);

        // Relaciones
        builder.HasMany(v => v.Documentos)
               .WithOne(d => d.Venta)
               .HasForeignKey(d => d.IdVentas)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(v => v.MetodosPago)
               .WithOne(mp => mp.Venta)
               .HasForeignKey(mp => mp.IdVentas)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(v => v.Inmueble)
               .WithOne(i => i.Venta)
               .HasForeignKey<Inmueble>(i => i.IdVentas)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
