using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Fila agregada del reporte cobros no realizados (GROUP BY mes de vigencia y MES_LETRAS).
/// Entidad keyless solo para resultados de <c>FromSqlRaw</c>.
/// </summary>
public class LiquidacionCobrosNoRealizadosDesgloseAgregadoRow
{
    /// <summary>
    /// Mes calendario de <c>FECHA_VIGENCIA</c> (equivalente a <c>ID</c> del query de negocio).
    /// </summary>
    [Column("Id")]
    public int Id { get; set; }

    /// <summary>
    /// Etiqueta de mes (<c>MES_LETRAS</c>).
    /// </summary>
    [Column("Fecha")]
    public string? Fecha { get; set; }

    /// <summary>
    /// Conteo de <c>ID_CLIENTE_PLAN_PRODUCTO</c> no nulos en el grupo.
    /// </summary>
    [Column("Cantidad")]
    public int Cantidad { get; set; }
}
