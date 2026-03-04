using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Fila de resultado del query de Liquidación Resumen (sl_rp_liquidacion_cabecera_resumen
/// LEFT JOIN sl_rp_liquidacion_pagos_mensuales y sl_rp_liquidacion_totales_devoluciones).
/// Entidad keyless solo para FromSqlRaw.
/// </summary>
public class LiquidacionResumenRow
{
    [Column("FECHA_ANIO_MES")]
    public string? FechaAnioMes { get; set; }

    [Column("SPONSOR")]
    public string? Sponsor { get; set; }

    [Column("PRODUCTO")]
    public string? Producto { get; set; }

    // Fabric/SQL suele devolver SUM() y columnas numéricas como bigint (Int64); mapeamos como long? y convertimos a decimal en el DTO.
    [Column("PLANES_VENDIDO")]
    public long? PlanesVendido { get; set; }

    [Column("COBROS_REALIZADOS")]
    public long? CobrosRealizados { get; set; }

    [Column("PRIMEROS_PAGOS")]
    public long? PrimerosPagos { get; set; }

    [Column("PAGOS_RECURRENTES")]
    public long? PagosRecurrentes { get; set; }

    [Column("NO_COBRADOS")]
    public long? NoCobrados { get; set; }

    // Columnas de sl_rp_liquidacion_totales_devoluciones; en Fabric suelen ser decimal/numeric (valores monetarios).
    [Column("TOTAL_SD")]
    public decimal? TotalSd { get; set; }

    [Column("DEVOLUCIONES")]
    public decimal? Devoluciones { get; set; }

    [Column("TOTAL_VENTAS")]
    public decimal? TotalVentas { get; set; }

    [Column("CMP_VALOR_NOTAS")]
    public decimal? CmpValorNotas { get; set; }

    [Column("ID_JSON")]
    public string? IdJson { get; set; }

    [Column("DESCRIPCION_JSON")]
    public string? DescripcionJson { get; set; }
}
