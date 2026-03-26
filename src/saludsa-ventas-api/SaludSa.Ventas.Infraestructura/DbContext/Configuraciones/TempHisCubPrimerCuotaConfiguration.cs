using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones;

/// <summary>
/// Configuración de Entity Framework para la entidad TempHisCubPrimerCuota
/// </summary>
public class TempHisCubPrimerCuotaConfiguration : IEntityTypeConfiguration<TempHisCubPrimerCuota>
{
    /// <summary>
    /// Configura la entidad TempHisCubPrimerCuota
    /// </summary>
    public void Configure(EntityTypeBuilder<TempHisCubPrimerCuota> builder)
    {
        builder.ToTable("TEMP_HIS_CUB_PRIMER_CUOTA", "Ventas");

        builder.HasKey(t => t.IdClientePlanProducto);

        builder.Property(t => t.IdClientePlanProducto)
               .HasColumnName("ID_CLIENTE_PLAN_PRODUCTO")
               .IsRequired();

        builder.Property(t => t.CmpFechaPagada)
               .HasColumnName("CMP_FECHA_PAGADA")
               .HasColumnType("datetime2")
               .IsRequired(false);

        builder.Property(t => t.IdEstadoDePago)
               .HasColumnName("ID_ESTADO_DE_PAGO")
               .IsRequired(false);
    }
}
