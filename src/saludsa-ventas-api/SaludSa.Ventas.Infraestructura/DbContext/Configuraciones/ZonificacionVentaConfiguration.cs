using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.ZonificacionVenta.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones;

/// <summary>
/// Configuración de Entity Framework para la entidad ZonificacionVenta
/// </summary>
public class ZonificacionVentaConfiguration : IEntityTypeConfiguration<ZonificacionVenta>
{
    public void Configure(EntityTypeBuilder<ZonificacionVenta> builder)
    {
        builder.ToTable("ZonificacionVenta", "Ventas");

        builder.HasKey(z => z.IdZonificacionVenta);

        builder.Property(z => z.IdZonificacionVenta)
               .ValueGeneratedNever(); // Los GUIDs se generan en la aplicación

        builder.Property(z => z.IdLugar)
               .IsRequired();

        builder.Property(z => z.IdUsuario)
               .IsRequired();

        builder.Property(z => z.Activo)
               .IsRequired();

        builder.Property(z => z.FechaCreacion)
               .IsRequired();

        builder.Property(z => z.FechaModificacion)
               .IsRequired();

        builder.Property(z => z.FechaEliminacion)
               .IsRequired(false);

        builder.Property(z => z.UsuarioCreacion)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(z => z.UsuarioModificacion)
               .HasMaxLength(100)
               .IsRequired(false);

        builder.Property(z => z.UsuarioEliminacion)
               .HasMaxLength(100)
               .IsRequired(false);

        builder.Property(z => z.IdCompania)
               .IsRequired();

        builder.Property(z => z.IdPerfil)
               .IsRequired(false);

        builder.Property(z => z.CodigoPerfil)
               .HasMaxLength(100)
               .IsRequired(false);

        builder.Property(z => z.FechaInicioCambio)
               .IsRequired(false);

        builder.Property(z => z.FechaFinCambio)
               .IsRequired(false);

        // Índices
        builder.HasIndex(z => z.Activo)
               .HasDatabaseName("IX_ZonificacionVenta_Activo");

        builder.HasIndex(z => z.IdCompania)
               .HasDatabaseName("IX_ZonificacionVenta_IdCompania");

        builder.HasIndex(z => z.IdLugar)
               .HasDatabaseName("IX_ZonificacionVenta_IdLugar");

        builder.HasIndex(z => z.IdUsuario)
               .HasDatabaseName("IX_ZonificacionVenta_IdUsuario");
    }
}
