using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_hechos_contratos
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

    [Column("ID_AGENCIA")]
    public short? IdAgencia { get; set; }

    [Column("ID_PRODUCTO")]
    public int? IdProducto { get; set; }

    [Column("ID_PLAN_PRODUCTO")]
    public int? IdPlanProducto { get; set; }

    [Column("ID_EMPRESA")]
    public short? IdEmpresa { get; set; }

    [Column("CMP_N_CERTIFICADO")]
    public string? CmpNCertificado { get; set; }

    [Column("NUMERO_CERTIFICADO")]
    public string? NumeroCertificado { get; set; }

    [Column("CMP_FECHA_VENTA")]
    public DateTime? CmpFechaVenta { get; set; }

    [Column("FECHA_VIGENCIA")]
    public DateTime? FechaVigencia { get; set; }

    [Column("FECHA_COBERTURA_DESDE")]
    public DateTime? FechaCoberturaDesde { get; set; }

    [Column("FECHA_HASTA")]
    public DateTime? FechaHasta { get; set; }

    [Column("FECHA_COBERTURA_HASTA")]
    public DateTime? FechaCoberturaHasta { get; set; }

    [Column("CMP_FECHA_CANCELACION")]
    public DateTime? CmpFechaCancelacion { get; set; }

    [Column("FECHA_CANCELACION")]
    public DateTime? FechaCancelacion { get; set; }

    [Column("ID_ESTADO_CONTRATO")]
    public int? IdEstadoContrato { get; set; }

    [Column("CMP_MONTO")]
    public decimal? CmpMonto { get; set; }

    [Column("FORMA_PAGO")]
    public string? FormaPago { get; set; }

    [Column("ID_PRIMER_PAGO")]
    public short? IdPrimerPago { get; set; }

    [Column("TIPO_VENTA")]
    public string? TipoVenta { get; set; }

    [Column("ESTADO_DESCRIPCION")]
    public string? EstadoDescripcion { get; set; }

    [Column("ESTADO")]
    public string? Estado { get; set; }

    [Column("MOTIVO_CANCELACION")]
    public string? MotivoCancelacion { get; set; }

    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }

    [Column("FECHA_DIGITALIZACION")]
    public DateTime? FechaDigitalizacion { get; set; }

    [Column("ID_SUCURSAL")]
    public short? IdSucursal { get; set; }

    [Column("SUCURSAL")]
    public string? Sucursal { get; set; }

    /// <summary>
    /// Columna JSON que contiene atributos dinámicos (zona, sucursal, agencia, etc.) - Códigos para filtrado
    /// </summary>
    [Column("ID_JSON")]
    public string? IdJson { get; set; }

    /// <summary>
    /// Columna JSON que contiene descripciones de atributos dinámicos (zona, sucursal, agencia, etc.) - Descripciones para visualización
    /// </summary>
    [Column("DESCRIPCION_JSON")]
    public string? DescripcionJson { get; set; }

    [Column("ID_SPONSOR")]
    public short? IdSponsor { get; set; }

    [Column("SPONSOR")]
    public string? Sponsor { get; set; }
}