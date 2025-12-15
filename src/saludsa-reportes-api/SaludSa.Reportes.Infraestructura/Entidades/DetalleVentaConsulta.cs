using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad específica para consultas de Reporte de Ventas
/// Contiene solo los campos necesarios para el reporte
/// </summary>
[Table("sl_rp_detalle_ventas")]
public class DetalleVentaConsulta
{
    [Column("SUCURSAL")]
    public string? Sucursal { get; set; }

    [Column("IDENTIFICACION_VENDEDOR")]
    public string? IdentificacionVendedor { get; set; }

    [Column("VENDEDOR")]
    public string? Vendedor { get; set; }

    [Column("IDENTIFICACION_CLIENTE")]
    public string? IdentificacionCliente { get; set; }

    [Column("CLIENTE")]
    public string? Cliente { get; set; }

    [Column("CERTIFICADO")]
    public string? Certificado { get; set; }

    [Column("PRIMER_PAGO")]
    public DateTime? PrimerPago { get; set; }

    [Column("FORMA_PAGO")]
    public string? FormaPago { get; set; }

    [Column("CUENTA")]
    public string? Cuenta { get; set; }

    [Column("CMP_FECHA_VENTA")]
    public DateTime? CmpFechaVenta { get; set; }

    [Column("TIPO_VENTA")]
    public string? TipoVenta { get; set; }

    [Column("ESTADO")]
    public string? Estado { get; set; }

    [Column("MONTO_PAGO")]
    public decimal? MontoPago { get; set; }

    [Column("PRODUCTO")]
    public string? Producto { get; set; }
}


