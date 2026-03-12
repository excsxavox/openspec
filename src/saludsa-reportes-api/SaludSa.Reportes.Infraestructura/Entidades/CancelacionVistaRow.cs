using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Fila de resultado del query de cancelaciones desde sl_rp_cancelaciones_automaticas y sl_rp_cancelaciones_retenidas.
/// Entidad keyless solo para FromSqlRaw.
/// Las columnas AMOSTRAR, EJECUTIVO_CALL_CENTER, OBSERVACION_CANCELACION, PLAN, PRODUCTO, GRUPO_PRODUCTO, ID_PLAN
/// se alían en el SQL para coincidir con los nombres esperados por el DTO.
/// </summary>
public class CancelacionVistaRow
{
    [Column("ID_SPONSOR")]
    public short? IdSponsor { get; set; }

    [Column("SPONSOR")]
    public string? Sponsor { get; set; }

    [Column("ID_SUCURSAL")]
    public int? IdSucursal { get; set; }

    [Column("SUCURSAL")]
    public string? Sucursal { get; set; }

    [Column("ID_VENDEDOR")]
    public short? IdVendedor { get; set; }

    [Column("IDENTIFICACION_VENDEDOR")]
    public string? IdentificacionVendedor { get; set; }

    [Column("NOMBRE_VENDEDOR")]
    public string? NombreVendedor { get; set; }

    [Column("CIUDAD")]
    public string? Ciudad { get; set; }

    [Column("ID_CLIENTE")]
    public int? IdCliente { get; set; }

    [Column("IDENTIFICACION_TITULAR")]
    public string? IdentificacionTitular { get; set; }

    [Column("NOMBRE_TITULAR")]
    public string? NombreTitular { get; set; }

    [Column("NUMERO_CERTIFICADO")]
    public string? NumeroCertificado { get; set; }

    [Column("FECHA_VENTA")]
    public DateTime? FechaVenta { get; set; }

    [Column("FECHA_COBERTURA_DESDE")]
    public DateTime? FechaCoberturaDesde { get; set; }

    [Column("FECHA_COBERTURA_HASTA")]
    public DateTime? FechaCoberturaHasta { get; set; }

    [Column("FECHA_REGISTRO")]
    public DateTime? FechaRegistro { get; set; }

    [Column("ESTADO")]
    public string? Estado { get; set; }

    [Column("CUOTAS_COBRADAS")]
    public long? CuotasCobradas { get; set; }

    [Column("RESPONSABLE_CANCELACION")]
    public string? ResponsableCancelacion { get; set; }

    [Column("MOTIVO_CANCELACION")]
    public string? MotivoCancelacion { get; set; }

    [Column("OBSERVACIONES")]
    public string? Observaciones { get; set; }

    [Column("CANAL")]
    public string? Canal { get; set; }

    [Column("ID_CLIENTE_PLAN_PRODUCTO")]
    public int? IdClientePlanProducto { get; set; }

    [Column("ID_PLAN_PRODUCTO")]
    public int? IdPlanProducto { get; set; }

    [Column("CMP_PLAN_PRODUCTO")]
    public string? CmpPlanProducto { get; set; }

    [Column("ID_PRODUCTO")]
    public int? IdProducto { get; set; }

    [Column("CMP_PRODUCTO")]
    public string? CmpProducto { get; set; }

    [Column("ID_GRUPO_PRODUCTO")]
    public short? IdGrupoProducto { get; set; }

    [Column("CMP_NOMBRE_GRUPO_PRODUCTO")]
    public string? CmpNombreGrupoProducto { get; set; }

    [Column("ID_TIPO_CANCELACION")]
    public int? IdTipoCancelacion { get; set; }

    [Column("ID_JSON")]
    public string? IdJson { get; set; }

    [Column("DESCRIPCION_JSON")]
    public string? DescripcionJson { get; set; }
}
