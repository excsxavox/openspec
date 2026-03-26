using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones;

/// <summary>
/// Configuración de Entity Framework para la entidad Inmueble
/// </summary>
public class InmuebleConfiguration : IEntityTypeConfiguration<Inmueble>
{
    public void Configure(EntityTypeBuilder<Inmueble> builder)
    {
        builder.ToTable("Inmuebles", "Ventas");

        builder.HasKey(i => i.IdInmuebles);

        builder.Property(i => i.IdVentas)
               .IsRequired();

        builder.Property(i => i.IdCatTipoBien)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(i => i.IdCatProvincia)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(i => i.IdCatCiudad)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(i => i.CallePrincipal)
               .HasMaxLength(200)
               .IsRequired();

        builder.Property(i => i.CalleSecundaria)
               .HasMaxLength(200);

        builder.Property(i => i.Sector)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(i => i.NombreConjunto)
               .HasMaxLength(200);

        builder.Property(i => i.NumeroManzana)
               .HasMaxLength(50);

        builder.Property(i => i.NumeroCasa)
               .HasMaxLength(50)
               .IsRequired();

        builder.Property(i => i.Numeracion)
               .HasMaxLength(100);

        builder.Property(i => i.DistanciaMarMetros)
               .HasPrecision(18, 2);

        builder.Property(i => i.EsRegionInsular)
               .IsRequired(false);

        builder.Property(i => i.EsZonaUrbana)
               .IsRequired(false);

        builder.Property(i => i.CumpleValidaciones)
               .IsRequired()
               .HasDefaultValue(false);

        builder.Property(i => i.Observaciones)
               .HasMaxLength(1000);

        builder.Property(i => i.DetalleEstructura)
               .HasMaxLength(int.MaxValue);

        // Configurar auditoría usando el método de extensión
        builder.ConfigureAuditoria();

        // Relación con Venta
        builder.HasOne(i => i.Venta)
               .WithOne(v => v.Inmueble)
               .HasForeignKey<Inmueble>(i => i.IdVentas)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
