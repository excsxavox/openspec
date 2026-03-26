using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Fila del reporte de componentes de tarifa y primas (CTE agregado_detallado + totales).
/// Entidad keyless solo para <see cref="Microsoft.EntityFrameworkCore.RelationalQueryableExtensions.FromSqlRaw"/>.
/// </summary>
public class TarifaPlanProductoComponentesPrimasRow
{
    [Column("NOMBRE_EMPRESA_COMPONENTE")]
    public string? NombreEmpresaComponente { get; set; }

    [Column("CMP_COMPONENTE_TARIFA")]
    public string? CmpComponenteTarifa { get; set; }

    [Column("CMP_PORCENTAJE")]
    public decimal? CmpPorcentaje { get; set; }

    [Column("TOTAL_DEBE")]
    public decimal? TotalDebe { get; set; }

    [Column("TOTAL_HABER")]
    public decimal? TotalHaber { get; set; }

    [Column("TOTAL")]
    public decimal? Total { get; set; }

    [Column("CMP_ES_PRINCIPAL")]
    public short? CmpEsPrincipal { get; set; }

    [Column("PRIMA_TOTAL")]
    public decimal? PrimaTotal { get; set; }

    [Column("PRIMA_NETA")]
    public decimal? PrimaNeta { get; set; }
}
