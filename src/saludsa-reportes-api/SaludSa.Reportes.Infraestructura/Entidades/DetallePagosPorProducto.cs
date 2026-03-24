using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Fila de la tabla sl_rp_detalle_pagos_por_producto (Fabric). Origen del reporte Detalle de Pagos Grupales.
/// No incluye ID_JSON ni columnas de grupo de producto; filtros de zonificación y grupo no aplican vía esta tabla.
/// </summary>
[Table("sl_rp_detalle_pagos_por_producto")]
public class DetallePagosPorProducto
{
    /// <summary>Identificador de empresa (ID_EMPRESA).</summary>
    [Column("ID_EMPRESA")]
    public short? IdEmpresa { get; set; }

    /// <summary>Identificador del producto.</summary>
    [Column("ID_PRODUCTO")]
    public int? IdProducto { get; set; }

    /// <summary>Nombre del producto.</summary>
    [Column("PRODUCTO")]
    public string? Producto { get; set; }

    /// <summary>Plan del producto (PLAN_PRODUCTO).</summary>
    [Column("PLAN_PRODUCTO")]
    public string? PlanProducto { get; set; }

    /// <summary>Identificador del titular (IDENTIFICACION).</summary>
    [Column("IDENTIFICACION")]
    public string? Identificacion { get; set; }

    /// <summary>Nombre completo del titular (NOMBRE_COMPLETO).</summary>
    [Column("NOMBRE_COMPLETO")]
    public string? NombreCompleto { get; set; }

    /// <summary>Total tarifa (TOTAL_TARIFA).</summary>
    [Column("TOTAL_TARIFA")]
    public decimal? TotalTarifa { get; set; }

    /// <summary>Fecha de venta.</summary>
    [Column("FECHA_VENTA")]
    public DateTime? FechaVenta { get; set; }

    /// <summary>Fecha de cancelación (sentinela 1900-01-01 = sin cancelación).</summary>
    [Column("FECHA_CANCELACION")]
    public DateTime? FechaCancelacion { get; set; }

    /// <summary>Identificador de plan producto en Fabric (ID_PLAN_PRODUCTO).</summary>
    [Column("ID_PLAN_PRODUCTO")]
    public int? IdPlan { get; set; }
}
