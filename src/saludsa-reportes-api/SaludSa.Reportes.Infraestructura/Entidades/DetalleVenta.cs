using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_detalle_ventas
/// </summary>
[Table("sl_rp_detalle_ventas")]
public class DetalleVenta
{
    [Column("ID_CLIENTE_PLAN_PRODUCTO")]
    public int? IdClientePlanProducto { get; set; }

    [Column("SUCURSAL")]
    public string? Sucursal { get; set; }

    [Column("IDENTIFICACION_VENDEDOR")]
    public string? IdentificacionVendedor { get; set; }

    [Column("NOMBRE_VENDEDOR")]
    public string? Vendedor { get; set; }

    [Column("CARGO_VENDEDOR")]
    public string? CargoVendedor { get; set; }

    [Column("IDENTIFICACION_TITULAR")]
    public string? IdentificacionCliente { get; set; }

    [Column("NOMBRE_TITULAR")]
    public string? Cliente { get; set; }

    [Column("PRODUCTO")]
    public string? Producto { get; set; }

    [Column("ID_PRODUCTO")]
    public int? IdProducto { get; set; }

    [Column("PLAN_PRODUCTO")]
    public string? PlanProducto { get; set; }

    [Column("ID_PLAN_PRODUCTO")]
    public int? IdPlanProducto { get; set; }

    [Column("NUM_CERTIFICADO")]
    public string? Certificado { get; set; }

    [Column("FECHA_ACTIVACION_PLAN")]
    public DateTime? FechaActivacionPlan { get; set; }

    [Column("MONTO_PAGO")]
    public decimal? MontoPago { get; set; }

    [Column("SPONSOR")]
    public string? Sponsor { get; set; }

    [Column("ESTADO")]
    public string? Estado { get; set; }

    [Column("FECHA_DIGITALIZACION")]
    public DateTime? FechaDigitalizacion { get; set; }

    [Column("FECHA_VIGENCIA")]
    public DateTime? FechaVigencia { get; set; }

    [Column("CMP_FECHA_VENTA")]
    public DateTime? CmpFechaVenta { get; set; }

    [Column("TIPO_VENTA")]
    public string? TipoVenta { get; set; }

    [Column("CUENTA")]
    public string? Cuenta { get; set; }

    [Column("IMPRESO")]
    public string? Impreso { get; set; }

    [Column("PRIMER_PAGO")]
    public string? PrimerPago { get; set; }

    [Column("FORMA_PAGO")]
    public string? FormaPago { get; set; }

    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }

    /// <summary>
    /// Columna JSON que contiene atributos dinámicos (región, área, sucursal, etc.)
    /// </summary>
    [Column("ID_JSON")]
    public string? IdJson { get; set; }

    /// <summary>
    /// Propiedad mapeada del JSON para uso en lógica de negocio (no mapeada directamente por EF como columna)
    /// </summary>
    [NotMapped]
    public Dictionary<string, object>? jsonDictionary { get; set; }
}

