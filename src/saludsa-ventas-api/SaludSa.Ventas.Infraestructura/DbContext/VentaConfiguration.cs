using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Certificado.Entidades;

public class VentaConfiguration : IEntityTypeConfiguration<Venta>
{
    public void Configure(EntityTypeBuilder<Venta> builder)
    {
        builder.ToTable("Venta");

        builder.HasKey(v => v.Id);

        builder.Property(v => v.Monto)
               .HasPrecision(18, 2)
               .IsRequired();

        builder.HasOne(v => v.Contratante)
               .WithMany(c => c.Ventas)
               .HasForeignKey(v => v.ContratanteId);

        builder.HasOne(v => v.Usuario)
               .WithMany(u => u.Ventas)
               .HasForeignKey(v => v.UsuarioId);

        builder.HasOne(v => v.PlanVenta)
               .WithMany(p => p.Ventas)
               .HasForeignKey(v => v.PlanVentaId);
    }
}