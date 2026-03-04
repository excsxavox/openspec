using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Fila de resultado del reporte de ventas y desempeño cuando se ejecuta el SQL VEP
/// (sl_rp_vep_ventas_base, sl_rp_vep_primer_pago, sl_rp_vep_anuladas).
/// </summary>
public class VentasDesempenoFilaSql
{
    /// <summary>Nombre de la sucursal.</summary>
    [Column("SUCURSAL")]
    public string? Sucursal { get; set; }

    /// <summary>Identificación del vendedor.</summary>
    [Column("IDENTIFICACION_VENDEDOR")]
    public string? IdentificacionVendedor { get; set; }

    /// <summary>Nombre del vendedor.</summary>
    [Column("NOMBRE_VENDEDOR")]
    public string? NombreVendedor { get; set; }

    /// <summary>Cargo del vendedor.</summary>
    [Column("CARGO_VENDEDOR")]
    public string? CargoVendedor { get; set; }

    /// <summary>Total vendidas.</summary>
    [Column("TOTAL_VENDIDAS")]
    public int TotalVendidas { get; set; }

    /// <summary>Total cobradas (cobros mismo mes).</summary>
    [Column("TOTAL_COBRADAS")]
    public int TotalCobradas { get; set; }

    /// <summary>Total no cobradas.</summary>
    [Column("TOTAL_NO_COBRADAS")]
    public int TotalNoCobradas { get; set; }

    /// <summary>Total anuladas.</summary>
    [Column("TOTAL_ANULADAS")]
    public int TotalAnuladas { get; set; }

    /// <summary>Total cobros mes anterior.</summary>
    [Column("TOTAL_MES_ANT")]
    public int TotalMesAnt { get; set; }

    /// <summary>ID del vendedor.</summary>
    [Column("ID_VENDEDOR")]
    public int? IdVendedor { get; set; }

    /// <summary>ID de la sucursal.</summary>
    [Column("ID_SUCURSAL")]
    public int? IdSucursal { get; set; }

    /// <summary>JSON con códigos de zonificación (para filtrado).</summary>
    [Column("ID_JSON")]
    public string? IdJson { get; set; }

    /// <summary>JSON de descripción para columnas dinámicas.</summary>
    [Column("DESCRIPCION_JSON")]
    public string? DescripcionJson { get; set; }
}
