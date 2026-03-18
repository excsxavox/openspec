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

    [Column("PRODUCTO")]
    public string? Producto { get; set; }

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

    [Column("TIPO_VENTA")]
    public string? TipoVenta { get; set; }

    [Column("FORMA_PAGO")]
    public string? FormaPago { get; set; }

    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }

    [Column("ID_GRUPO_PRODUCTO")]
    public short? IdGrupoProducto { get; set; }

    [Column("ID_PRODUCTO")]
    public int? IdProducto { get; set; }

    [Column("ID_REGION")]
    public short? IdRegion { get; set; }

    [Column("CMP_REGION")]
    public string? CmpRegion { get; set; }

    [Column("ID_JSON")]
    public string? IdJson { get; set; }

    [Column("IDENTIFICACION_TITULAR")]
    public string? IdentificacionTitular { get; set; }

    [Column("NOMBRE_TITULAR")]
    public string? NombreTitular { get; set; }

    [Column("ID_SPONSOR")]
    public short? IdSponsor { get; set; }

    [Column("GRUPO_PRODUCTO")]
    public string? GrupoProducto { get; set; }

    [Column("ID_PLAN")]
    public int? IdPlan { get; set; }

    [Column("PLAN")]
    public string? Plan { get; set; }

    [Column("FECHA_VENTA")]
    public DateTime? FechaVenta { get; set; }

    [Column("ID_SUCURSAL")]
    public short? IdSucursal { get; set; }

    [Column("NUMERO_CERTIFICADO")]
    public string? NumeroCertificado { get; set; }

    [Column("FECHA_COBERTURA_DESDE")]
    public DateTime? FechaCoberturaDesde { get; set; }

    [Column("FECHA_COBERTURA_HASTA")]
    public DateTime? FechaCoberturaHasta { get; set; }

    [Column("IDENTIFICACION_VENDEDOR")]
    public string? IdentificacionVendedor { get; set; }

    [Column("NOMBRE_VENDEDOR")]
    public string? NombreVendedor { get; set; }

    [Column("FECHA_PRIMER_PAGO")]
    public DateTime? FechaPrimerPago { get; set; }

    [Column("ID_VENDEDOR")]
    public short? IdVendedor { get; set; }

    [Column("DESCRIPCION_JSON")]
    public string? DescripcionJson { get; set; }

    [Column("CARGO_VENDEDOR")]
    public string? CargoVendedor { get; set; }

    [Column("TIPO_DE_CUENTA")]
    public string? TipoDeCuenta { get; set; }

    [Column("IMPRESO")]
    public string? Impreso { get; set; }

    [Column("PERIODO")]
    public int? Periodo { get; set; }

    [Column("TOTAL_TARIFA")]
    public decimal? TotalTarifa { get; set; }

    [Column("ESTADO_DIGITALIZACION")]
    public string? EstadoDigitalizacion { get; set; }

    [Column("FECHA_CANCELACION")]
    public DateTime? FechaCancelacion { get; set; }

    [Column("PERIODO_CANCELACION")]
    public int? PeriodoCancelacion { get; set; }

    [Column("PRIMER_PAGO")]
    public string? PrimerPago { get; set; }

    /// <summary>
    /// Propiedad mapeada del JSON para uso en lógica de negocio (no mapeada directamente por EF como columna)
    /// </summary>
    [NotMapped]
    public Dictionary<string, object>? jsonDictionary { get; set; }
}

