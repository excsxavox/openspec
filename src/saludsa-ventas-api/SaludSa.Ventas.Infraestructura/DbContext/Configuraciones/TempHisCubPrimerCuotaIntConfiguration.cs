using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones;

/// <summary>
/// Configuración de Entity Framework para la entidad TempHisCubPrimerCuotaInt
/// </summary>
public class TempHisCubPrimerCuotaIntConfiguration : IEntityTypeConfiguration<TempHisCubPrimerCuotaInt>
{
    /// <summary>
    /// Configura la entidad TempHisCubPrimerCuotaInt
    /// </summary>
    public void Configure(EntityTypeBuilder<TempHisCubPrimerCuotaInt> builder)
    {
        builder.ToTable("TEMP_HIS_CUB_PRIMER_CUOTA_INT", "Ventas");

        builder.HasKey(t => t.IdClientePlanProducto);

        builder.Property(t => t.IdClientePlanProducto)
               .HasColumnName("ID_CLIENTE_PLAN_PRODUCTO")
               .IsRequired();

        builder.Property(t => t.CmpFechaPagada)
               .HasColumnName("CMP_FECHA_PAGADA")
               .HasColumnType("datetime2")
               .IsRequired();

        builder.Property(t => t.CmpMonto)
               .HasColumnName("CMP_MONTO")
               .HasColumnType("decimal(12,2)")
               .IsRequired();

        builder.Property(t => t.TienePagoPrimeraCuota)
               .HasColumnName("TIENE_PAGO_PRIMERA_CUOTA")
               .HasColumnType("tinyint")
               .IsRequired();
    }
}
