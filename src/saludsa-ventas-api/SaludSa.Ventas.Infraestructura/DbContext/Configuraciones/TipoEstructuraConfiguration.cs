using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones
{
    public class TipoEstructuraConfiguration : IEntityTypeConfiguration<TipoEstructura>
    {
        public void Configure(EntityTypeBuilder<TipoEstructura> builder)
        {
            builder.ToTable("TipoEstructuras", "Inmuebles");

            builder.HasKey(te => te.Id);

            builder.Property(te => te.IdDatosInmuebles)
                   .IsRequired();

            builder.Property(te => te.ParteEstructura)
                   .HasMaxLength(200)
                   .IsRequired();

            builder.Property(te => te.MaterialCatalogoId)
                   .HasMaxLength(100)
                   .IsRequired();

            builder.Property(te => te.Activo)
                   .IsRequired()
                   .HasDefaultValue(true);

            builder.Property(te => te.FechaCreacion)
                   .IsRequired();

            builder.Property(te => te.UsuarioCreacion)
                   .HasMaxLength(100)
                   .IsRequired();

            // Relación
            builder.HasOne(te => te.DatosInmueble)
                   .WithMany(di => di.TipoEstructuras)
                   .HasForeignKey(te => te.IdDatosInmuebles)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}