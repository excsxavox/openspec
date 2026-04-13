using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_hechos_contratos_pagos (reporte total por fecha de cobro).
/// </summary>
[Table("sl_rp_hechos_contratos_pagos")]
public class HechoContratoPago
{
    [Column("ID_CLIENTE")]
    public int? IdCliente { get; set; }

    [Column("TIPO_IDENTIFICACION")]
    public string? TipoIdentificacion { get; set; }

    [Column("IDENTIFICACION_TITULAR")]
    public string? IdentificacionTitular { get; set; }

    [Column("NOMBRE_TITULAR")]
    public string? NombreTitular { get; set; }

    [Column("NACIONALIDAD_TITULAR")]
    public string? NacionalidadTitular { get; set; }

    [Column("ID_PRODUCTO")]
    public int? IdProducto { get; set; }

    [Column("PRODUCTO")]
    public string? Producto { get; set; }

    [Column("ID_PLAN")]
    public int? IdPlan { get; set; }

    [Column("PLAN")]
    public string? Plan { get; set; }

    [Column("FECHA_ACTIVACION_PLAN")]
    public DateTime? FechaActivacionPlan { get; set; }

    [Column("ID_GRUPO_PRODUCTO")]
    public short? IdGrupoProducto { get; set; }

    [Column("GRUPO_PRODUCTO")]
    public string? GrupoProducto { get; set; }

    [Column("ID_PLAN_DETALLE")]
    public int? IdPlanDetalle { get; set; }

    [Column("ID_CLIENTE_PLAN_PRODUCTO")]
    public int? IdClientePlanProducto { get; set; }

    [Column("IDENTIFICACION_CONTRATANTE")]
    public string? IdentificacionContratante { get; set; }

    [Column("NOMBRE_CONTRATANTE")]
    public string? NombreContratante { get; set; }

    [Column("ID_SPONSOR")]
    public short? IdSponsor { get; set; }

    [Column("SPONSOR")]
    public string? Sponsor { get; set; }

    [Column("ID_SUCURSAL")]
    public short? IdSucursal { get; set; }

    [Column("SUCURSAL")]
    public string? Sucursal { get; set; }

    [Column("ID_VENDEDOR")]
    public short? IdVendedor { get; set; }

    [Column("IDENTIFICACION_VENDEDOR")]
    public string? IdentificacionVendedor { get; set; }

    [Column("NOMBRE_VENDEDOR")]
    public string? NombreVendedor { get; set; }

    [Column("CARGO_VENDEDOR")]
    public string? CargoVendedor { get; set; }

    [Column("NUMERO_CERTIFICADO")]
    public string? NumeroCertificado { get; set; }

    [Column("FECHA_COBERTURA_DESDE")]
    public DateTime? FechaCoberturaDesde { get; set; }

    [Column("FECHA_COBERTURA_HASTA")]
    public DateTime? FechaCoberturaHasta { get; set; }

    /// <summary>
    /// En sl_rp_hechos_contratos_pagos la columna se llama FECHA_VENTA (no CMP_FECHA_VENTA).
    /// </summary>
    [Column("FECHA_VENTA")]
    public DateTime? CmpFechaVenta { get; set; }

    [Column("FECHA_PAGADA")]
    public DateTime? FechaPagada { get; set; }

    [Column("FECHA_CANCELACION")]
    public DateTime? FechaCancelacion { get; set; }

    [Column("PERIODO_CANCELACION")]
    public int? PeriodoCancelacion { get; set; }

    [Column("ID_ESTADO_CONTRATO")]
    public int? IdEstadoContrato { get; set; }

    [Column("VALOR_PAGADO")]
    public decimal? ValorPagado { get; set; }

    [Column("CMP_MONTO")]
    public decimal? CmpMonto { get; set; }

    [Column("TOTAL_TARIFA")]
    public decimal? TotalTarifa { get; set; }

    [Column("ID_FORMA_PAGO")]
    public int? IdFormaPago { get; set; }

    [Column("FORMA_PAGO")]
    public string? FormaPago { get; set; }

    [Column("ID_TIPO_CUENTA")]
    public int? IdTipoCuenta { get; set; }

    [Column("TIPO_CUENTA")]
    public string? TipoCuenta { get; set; }

    [Column("ID_PRIMER_PAGO")]
    public int? IdPrimerPago { get; set; }

    [Column("TIPO_VENTA")]
    public string? TipoVenta { get; set; }

    [Column("ESTADO")]
    public string? Estado { get; set; }

    [Column("MOTIVO_CANCELACION")]
    public string? MotivoCancelacion { get; set; }

    [Column("RETENIDO_CANCELACION")]
    public int? RetenidoCancelacion { get; set; }

    [Column("FECHA_DIGITALIZACION")]
    public DateTime? FechaDigitalizacion { get; set; }

    [Column("ESTADO_DIGITALIZACION")]
    public string? EstadoDigitalizacion { get; set; }

    [Column("ID_JSON")]
    public string? IdJson { get; set; }

    [Column("DESCRIPCION_JSON")]
    public string? DescripcionJson { get; set; }

    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }
}
