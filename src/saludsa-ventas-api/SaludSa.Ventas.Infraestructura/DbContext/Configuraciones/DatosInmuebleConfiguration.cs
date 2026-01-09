using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones
{
    public class DatosInmuebleConfiguration : IEntityTypeConfiguration<DatosInmueble>
    {
        public void Configure(EntityTypeBuilder<DatosInmueble> builder)
        {
            builder.ToTable("DatosInmuebles", "Inmuebles");

            builder.HasKey(di => di.Id);

            builder.Property(di => di.IdCompania)
                   .IsRequired();

            builder.Property(di => di.IdClientes)
                   .IsRequired();

            builder.Property(di => di.ProvinciaCatalogoId)
                   .HasMaxLength(100)
                   .IsRequired();

            builder.Property(di => di.CallePrincipal)
                   .HasMaxLength(200);

            builder.Property(di => di.Numeracion)
                   .HasMaxLength(50);

            builder.Property(di => di.CalleSecundaria)
                   .HasMaxLength(200);

            builder.Property(di => di.Sector)
                   .HasMaxLength(100);

            builder.Property(di => di.NombreConjunto)
                   .HasMaxLength(200);

            builder.Property(di => di.NumeroManzana)
                   .HasMaxLength(50);

            builder.Property(di => di.NumeroCasa)
                   .HasMaxLength(50);

            builder.Property(di => di.Activo)
                   .IsRequired()
                   .HasDefaultValue(true);

            builder.Property(di => di.FechaCreacion)
                   .IsRequired();

            builder.Property(di => di.UsuarioCreacion)
                   .HasMaxLength(100)
                   .IsRequired();

            // Relaciones
            builder.HasOne(di => di.ValidacionesInmueble)
                   .WithOne(vi => vi.DatosInmueble)
                   .HasForeignKey<ValidacionesInmueble>(vi => vi.IdDatosInmuebles)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}