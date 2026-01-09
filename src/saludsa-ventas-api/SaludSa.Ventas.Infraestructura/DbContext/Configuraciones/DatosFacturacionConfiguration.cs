using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones
{
    public class DatosFacturacionConfiguration : IEntityTypeConfiguration<DatosFacturacion>
    {
        public void Configure(EntityTypeBuilder<DatosFacturacion> builder)
        {
            builder.ToTable("DatosFacturaciones", "Pagos");

            builder.HasKey(df => df.Id);

            builder.Property(df => df.IdPagoVentas)
                   .IsRequired();

            builder.Property(df => df.RazonSocial)
                   .HasMaxLength(200)
                   .IsRequired();

            builder.Property(df => df.NumeroIdentificacion)
                   .HasMaxLength(50)
                   .IsRequired();

            builder.Property(df => df.Direccion)
                   .HasMaxLength(500);

            builder.Property(df => df.Telefono)
                   .HasMaxLength(20);

            builder.Property(df => df.Correo)
                   .HasMaxLength(100);

            builder.Property(df => df.Activo)
                   .IsRequired()
                   .HasDefaultValue(true);

            builder.Property(df => df.FechaCreacion)
                   .IsRequired();

            builder.Property(df => df.UsuarioCreacion)
                   .HasMaxLength(100)
                   .IsRequired();
        }
    }
}