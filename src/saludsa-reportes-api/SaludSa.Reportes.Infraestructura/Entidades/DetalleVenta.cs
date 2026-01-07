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

    // Columna CARGO_VENDEDOR no disponible aún en BD - se envía vacío al frontend
    [NotMapped]
    public string? CargoVendedor { get; set; }

    [Column("IDENTIFICACION_TITULAR")]
    public string? IdentificacionCliente { get; set; }

    [Column("NOMBRE_TITULAR")]
    public string? Cliente { get; set; }

    [Column("PRODUCTO")]
    public string? Producto { get; set; }

    [Column("ID_PRODUCTO")]
    public int? IdProducto { get; set; }

    [Column("PLAN")]
    public string? PlanProducto { get; set; }

    [Column("ID_PLAN")]
    public int? IdPlanProducto { get; set; }

    [Column("NUMERO_CERTIFICADO")]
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

    [Column("FECHA_COBERTURA_DESDE")]
    public DateTime? FechaVigencia { get; set; }

    [Column("FECHA_VENTA")]
    public DateTime? CmpFechaVenta { get; set; }

    [Column("TIPO_VENTA")]
    public string? TipoVenta { get; set; }

    [Column("TIPO_DE_CUENTA")]
    public string? Cuenta { get; set; }

    [Column("IMPRESO")]
    public string? Impreso { get; set; }

    [Column("FECHA_PRIMER_PAGO")]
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

