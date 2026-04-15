using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_hechos_contratos (esquema SPR_ASB_CONSULTA_SEGUROS_CONSOLIDADO)
/// </summary>
[Table("sl_rp_hechos_contratos")]
public class HechoContrato
{
    [Column("ID_CLIENTE_PLAN_PRODUCTO")]
    public int? IdClientePlanProducto { get; set; }

    [Column("ID_CLIENTE")]
    public int? IdCliente { get; set; }

    [Column("ID_VENDEDOR")]
    public short? IdVendedor { get; set; }

    [Column("ID_PRODUCTO")]
    public int? IdProducto { get; set; }

    [Column("CMP_FECHA_VENTA")]
    public DateTime? CmpFechaVenta { get; set; }

    [Column("ID_ESTADO_CONTRATO")]
    public int? IdEstadoContrato { get; set; }

    [Column("CMP_MONTO")]
    public decimal? CmpMonto { get; set; }

    [Column("ID_PRIMER_PAGO")]
    public int? IdPrimerPago { get; set; }

    [Column("TIPO_VENTA")]
    public string? TipoVenta { get; set; }

    [Column("MOTIVO_CANCELACION")]
    public string? MotivoCancelacion { get; set; }

    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }

    [Column("FECHA_DIGITALIZACION")]
    public DateTime? FechaDigitalizacion { get; set; }

    [Column("ID_JSON")]
    public string? IdJson { get; set; }

    [Column("ID_SPONSOR")]
    public short? IdSponsor { get; set; }

    [Column("SPONSOR")]
    public string? Sponsor { get; set; }

    [Column("ID_SUCURSAL")]
    public short? IdSucursal { get; set; }

    [Column("SUCURSAL")]
    public string? Sucursal { get; set; }

    [Column("NUMERO_CERTIFICADO")]
    public string? NumeroCertificado { get; set; }

    [Column("FECHA_COBERTURA_DESDE")]
    public DateTime? FechaCoberturaDesde { get; set; }

    [Column("FECHA_COBERTURA_HASTA")]
    public DateTime? FechaCoberturaHasta { get; set; }

    [Column("FECHA_CANCELACION")]
    public DateTime? FechaCancelacion { get; set; }

    [Column("ESTADO")]
    public string? Estado { get; set; }

    [Column("TIPO_IDENTIFICACION")]
    public string? TipoIdentificacion { get; set; }

    [Column("IDENTIFICACION_TITULAR")]
    public string? IdentificacionTitular { get; set; }

    [Column("NOMBRE_TITULAR")]
    public string? NombreTitular { get; set; }

    /// <summary>
    /// Nacionalidad del titular (texto o código según el lakehouse; columna <c>NACIONALIDAD_TITULAR</c>).
    /// </summary>
    [Column("NACIONALIDAD_TITULAR")]
    public string? NacionalidadTitular { get; set; }

    [Column("IDENTIFICACION_CONTRATANTE")]
    public string? IdentificacionContratante { get; set; }

    [Column("NOMBRE_CONTRATANTE")]
    public string? NombreContratante { get; set; }

    [Column("IDENTIFICACION_VENDEDOR")]
    public string? IdentificacionVendedor { get; set; }

    [Column("NOMBRE_VENDEDOR")]
    public string? NombreVendedor { get; set; }

    [Column("CARGO_VENDEDOR")]
    public string? CargoVendedor { get; set; }

    [Column("PLAN")]
    public string? Plan { get; set; }

    [Column("DESCRIPCION_JSON")]
    public string? DescripcionJson { get; set; }

    [Column("ID_PLAN_DETALLE")]
    public int? IdPlanDetalle { get; set; }

    [Column("ID_FORMA_PAGO")]
    public int? IdFormaPago { get; set; }

    [Column("FORMA_PAGO")]
    public string? FormaPago { get; set; }

    [Column("ID_TIPO_CUENTA")]
    public int? IdTipoCuenta { get; set; }

    [Column("TIPO_CUENTA")]
    public string? TipoCuenta { get; set; }

    [Column("TOTAL_TARIFA")]
    public decimal? TotalTarifa { get; set; }

    [Column("ESTADO_DIGITALIZACION")]
    public short? EstadoDigitalizacion { get; set; }

    [Column("PRODUCTO")]
    public string? Producto { get; set; }

    [Column("ID_PLAN")]
    public int? IdPlan { get; set; }

    [Column("ID_GRUPO_PRODUCTO")]
    public short? IdGrupoProducto { get; set; }

    [Column("GRUPO_PRODUCTO")]
    public string? GrupoProducto { get; set; }

    [Column("PERIODO_CANCELACION")]
    public int? PeriodoCancelacion { get; set; }

    [Column("FECHA_ACTIVACION_PLAN")]
    public DateTime? FechaActivacionPlan { get; set; }
}
