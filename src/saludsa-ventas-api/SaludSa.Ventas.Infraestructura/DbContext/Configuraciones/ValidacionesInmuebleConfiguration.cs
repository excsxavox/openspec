using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones
{
    public class ValidacionesInmuebleConfiguration : IEntityTypeConfiguration<ValidacionesInmueble>
    {
        public void Configure(EntityTypeBuilder<ValidacionesInmueble> builder)
        {
            builder.ToTable("ValidacionesInmuebles", "Inmuebles");

            builder.HasKey(vi => vi.Id);

            builder.Property(vi => vi.IdDatosInmuebles)
                   .IsRequired();

            builder.Property(vi => vi.DistanciaMarMetros)
                   .HasPrecision(18, 2);

            builder.Property(vi => vi.Activo)
                   .IsRequired()
                   .HasDefaultValue(true);

            builder.Property(vi => vi.FechaCreacion)
                   .IsRequired();

            builder.Property(vi => vi.UsuarioCreacion)
                   .HasMaxLength(100)
                   .IsRequired();
        }
    }
}