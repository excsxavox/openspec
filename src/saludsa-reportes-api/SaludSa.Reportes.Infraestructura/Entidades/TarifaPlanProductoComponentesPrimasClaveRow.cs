using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Fila de claves de agrupación del reporte componentes primas (fase 1 de exportación por lotes; solo <see cref="Microsoft.EntityFrameworkCore.RelationalQueryableExtensions.FromSqlRaw"/>).
/// </summary>
public class TarifaPlanProductoComponentesPrimasClaveRow
{
    [Column("NOMBRE_EMPRESA_COMPONENTE")]
    public string? NombreEmpresaComponente { get; set; }

    [Column("CMP_COMPONENTE_TARIFA")]
    public string? CmpComponenteTarifa { get; set; }

    [Column("CMP_ES_PRINCIPAL")]
    public short? CmpEsPrincipal { get; set; }

    [Column("ID_COMPONENTE_TARIFA_PADRE")]
    public int? IdComponenteTarifaPadre { get; set; }
}
