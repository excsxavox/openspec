using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones;

public class VentaConfiguration : IEntityTypeConfiguration<Venta>
{
    public void Configure(EntityTypeBuilder<Venta> builder)
    {
        builder.ToTable("Ventas", "Ventas");

        builder.HasKey(v => v.IdVentas);

        builder.Property(v => v.IdVentas)
               .ValueGeneratedNever(); // Los GUIDs se generan en la aplicación, no en la BD

        builder.Property(v => v.IdVentasPadre)
               .IsRequired(false);

        builder.Property(v => v.IdCompania)
               .IsRequired();

        builder.Property(v => v.IdClienteTipoContratante)
               .IsRequired();

        builder.Property(v => v.IdClienteTipoTitular)
               .IsRequired();

        builder.Property(v => v.IdIntervinienteTipoFacturacion)
               .HasColumnName("IdIntervinienteTipoFacturacion")
               .IsRequired();

        builder.Property(v => v.IdIntervinienteEmpresa)
               .HasColumnName("IdIntervinienteEmpresa")
               .IsRequired(false);

        builder.Property(v => v.IdGrupoProducto)
               .IsRequired();

        builder.Property(v => v.IdProducto)
               .IsRequired();

        builder.Property(v => v.IdPlan)
               .IsRequired();

        builder.Property(v => v.IdCatPeriodicidadPago)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(v => v.Monto)
               .HasPrecision(18, 2)
               .IsRequired();

        builder.Property(v => v.IdMetodosPago)
               .HasColumnName("IdMetodosPago")
               .IsRequired(false)
               .HasConversion(
                   // Convertir de Guid? a string para escribir en BD
                   guid => guid.HasValue ? guid.Value.ToString() : null,
                   // Convertir de string a Guid? para leer de BD
                   str => ConvertirStringAGuidNullable(str));

        builder.Property(v => v.IdCatEtapa)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(v => v.IdCatEstado)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(v => v.IdCatTipoVenta)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(v => v.Activo)
               .IsRequired()
               .HasDefaultValue(true);

        builder.Property(v => v.IdVendedor)
               .IsRequired();

        builder.Property(v => v.IdJerarquiaZona)
               .IsRequired();

        builder.Property(v => v.IdLugar)
               .IsRequired();

        builder.Property(v => v.FechaVenta)
               .HasColumnType("datetime2")
               .IsRequired(false);

        builder.Property(v => v.CoberturaHasta)
               .HasColumnType("datetime2")
               .IsRequired(false);

        builder.Property(v => v.CoberturaMesGracia)
               .IsRequired(false);

        builder.Property(v => v.IdCatPeriodo)
               .HasMaxLength(100)
               .IsRequired(false);

        builder.Property(v => v.AceptacionManejoInformacion)
               .HasMaxLength(100)
               .IsRequired(false);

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
        builder.HasOne(v => v.VentaPadre)
               .WithMany(v => v.VentasHijas)
               .HasForeignKey(v => v.IdVentasPadre)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(v => v.Documentos)
               .WithOne(d => d.Venta)
               .HasForeignKey(d => d.IdVentas)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(v => v.Inmueble)
               .WithOne(i => i.Venta)
               .HasForeignKey<Inmueble>(i => i.IdVentas)
               .OnDelete(DeleteBehavior.Restrict);
    }

    /// <summary>
    /// Convierte un string a Guid? sin usar out parameters (requerido para conversores de EF Core)
    /// </summary>
    private static Guid? ConvertirStringAGuidNullable(string? str)
    {
        if (string.IsNullOrWhiteSpace(str))
            return null;

        try
        {
            return new Guid(str);
        }
        catch
        {
            return null;
        }
    }
}