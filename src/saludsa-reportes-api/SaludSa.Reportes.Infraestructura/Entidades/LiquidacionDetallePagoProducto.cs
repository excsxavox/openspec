using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Fila de la tabla sl_rp_liquidacion_detalle_pago_producto (Fabric).
/// Origen del Reporte de Detalle de Pagos: consulta, exportación y totales.
/// </summary>
[Table("sl_rp_liquidacion_detalle_pago_producto")]
public class LiquidacionDetallePagoProducto
{
    /// <summary>Identificador del pago/cuota.</summary>
    [Column("ID_PAGO_CUOTA")]
    public int? IdPagoCuota { get; set; }

    /// <summary>Estado del pago (ej. 6 cobrado, 64 devolución) — usado en agregados de totales.</summary>
    [Column("ID_ESTADO_DE_PAGO")]
    public int? IdEstadoDePago { get; set; }

    /// <summary>Medio de pago: C cuenta, T tarjeta.</summary>
    [Column("MEDIO_DE_PAGO")]
    public string? MedioDePago { get; set; }

    /// <summary>Monto del pago (CMP_MONTO).</summary>
    [Column("CMP_MONTO")]
    public decimal? CmpMonto { get; set; }

    /// <summary>Monto tarifa para cobro tarjeta (CMP_MONTO_TARIFA).</summary>
    [Column("CMP_MONTO_TARIFA")]
    public decimal? CmpMontoTarifa { get; set; }

    /// <summary>Valor retención / impuesto (CMP_VALOR_RETENCION).</summary>
    [Column("CMP_VALOR_RETENCION")]
    public decimal? CmpValorRetencion { get; set; }

    /// <summary>Identificador del sponsor.</summary>
    [Column("ID_SPONSOR")]
    public short? IdSponsor { get; set; }

    /// <summary>Nombre del sponsor.</summary>
    [Column("SPONSOR")]
    public string? Sponsor { get; set; }

    /// <summary>Fecha pagada (filtro de período CMP_FECHA_PAGADA).</summary>
    [Column("CMP_FECHA_PAGADA")]
    public DateTime? CmpFechaPagada { get; set; }

    /// <summary>Número de póliza.</summary>
    [Column("NUMERO_POLIZA")]
    public string? NumeroPoliza { get; set; }

    /// <summary>Número de certificado.</summary>
    [Column("NUMERO_CERTIFICADO")]
    public string? NumeroCertificado { get; set; }

    /// <summary>Tipo de identificación del titular/cliente.</summary>
    [Column("TIPO_IDENTIFICACION")]
    public string? TipoIdentificacion { get; set; }

    /// <summary>Número de identificación.</summary>
    [Column("NUMERO_IDENTIFICACION")]
    public string? NumeroIdentificacion { get; set; }

    /// <summary>Nombres del cliente / asegurado (NOMBRES_CLIENTE).</summary>
    [Column("NOMBRES_CLIENTE")]
    public string? NombresCliente { get; set; }

    /// <summary>Tipo de cuenta.</summary>
    [Column("TIPO_CUENTA")]
    public string? TipoCuenta { get; set; }

    /// <summary>Plan.</summary>
    [Column("PLAN")]
    public string? Plan { get; set; }

    /// <summary>Identificador del producto (ID_PRODUCTO).</summary>
    [Column("ID_PRODUCTO")]
    public int? IdProducto { get; set; }

    /// <summary>Producto (nombre).</summary>
    [Column("PRODUCTO")]
    public string? Producto { get; set; }

    /// <summary>Identificador del grupo de producto (ID_GRUPO_PRODUCTO). Fabric puede devolver int.</summary>
    [Column("ID_GRUPO_PRODUCTO")]
    public int? IdGrupoProducto { get; set; }

    /// <summary>Grupo de producto (nombre).</summary>
    [Column("GRUPO_PRODUCTO")]
    public string? GrupoProducto { get; set; }

    /// <summary>Fecha vigencia (FECHA_VIGENCIA).</summary>
    [Column("FECHA_VIGENCIA")]
    public DateTime? FechaVigencia { get; set; }

    /// <summary>Primer pago (PRIMER_PAGO).</summary>
    [Column("PRIMER_PAGO")]
    public DateTime? PrimerPago { get; set; }

    /// <summary>Identificador JSON para filtros de zonificación.</summary>
    [Column("ID_JSON")]
    public string? IdJson { get; set; }

    /// <summary>Descripción JSON asociada a la fila.</summary>
    [Column("DESCRIPCION_JSON")]
    public string? DescripcionJson { get; set; }

    /// <summary>Identificador de sucursal.</summary>
    [Column("ID_SUCURSAL")]
    public short? IdSucursal { get; set; }

    /// <summary>Identificador de plan.</summary>
    [Column("ID_PLAN")]
    public int? IdPlan { get; set; }
}
