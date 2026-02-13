using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_hechos_contratos
/// </summary>
[Table("sl_rp_hechos_contratos")]
public class HechoContrato
{
    /// <summary>
    /// Identificador único del cliente-plan-producto (clave primaria del contrato)
    /// </summary>
    [Column("ID_CLIENTE_PLAN_PRODUCTO")]
    public int? IdClientePlanProducto { get; set; }

    /// <summary>
    /// Identificador único del cliente
    /// </summary>
    [Column("ID_CLIENTE")]
    public int? IdCliente { get; set; }

    /// <summary>
    /// Identificador único del vendedor
    /// </summary>
    [Column("ID_VENDEDOR")]
    public short? IdVendedor { get; set; }

    /// <summary>
    /// Identificador único de la agencia
    /// </summary>
    [Column("ID_AGENCIA")]
    public short? IdAgencia { get; set; }

    /// <summary>
    /// Identificador único del producto
    /// </summary>
    [Column("ID_PRODUCTO")]
    public int? IdProducto { get; set; }

    /// <summary>
    /// Identificador único del plan de producto
    /// </summary>
    [Column("ID_PLAN_PRODUCTO")]
    public int? IdPlanProducto { get; set; }

    /// <summary>
    /// Identificador único de la empresa
    /// </summary>
    [Column("ID_EMPRESA")]
    public short? IdEmpresa { get; set; }

    /// <summary>
    /// Número de certificado (formato interno)
    /// </summary>
    [Column("CMP_N_CERTIFICADO")]
    public string? CmpNCertificado { get; set; }

    /// <summary>
    /// Número de certificado del contrato
    /// </summary>
    [Column("NUMERO_CERTIFICADO")]
    public string? NumeroCertificado { get; set; }

    /// <summary>
    /// Fecha en que se realizó la venta del contrato
    /// </summary>
    [Column("CMP_FECHA_VENTA")]
    public DateTime? CmpFechaVenta { get; set; }

    /// <summary>
    /// Fecha de vigencia del contrato
    /// </summary>
    [Column("FECHA_VIGENCIA")]
    public DateTime? FechaVigencia { get; set; }

    /// <summary>
    /// Fecha de inicio de cobertura del contrato
    /// </summary>
    [Column("FECHA_COBERTURA_DESDE")]
    public DateTime? FechaCoberturaDesde { get; set; }

    /// <summary>
    /// Fecha hasta la cual es válido el contrato
    /// </summary>
    [Column("FECHA_HASTA")]
    public DateTime? FechaHasta { get; set; }

    /// <summary>
    /// Fecha de fin de cobertura del contrato
    /// </summary>
    [Column("FECHA_COBERTURA_HASTA")]
    public DateTime? FechaCoberturaHasta { get; set; }

    /// <summary>
    /// Fecha de cancelación del contrato (formato interno)
    /// </summary>
    [Column("CMP_FECHA_CANCELACION")]
    public DateTime? CmpFechaCancelacion { get; set; }

    /// <summary>
    /// Fecha de cancelación del contrato
    /// </summary>
    [Column("FECHA_CANCELACION")]
    public DateTime? FechaCancelacion { get; set; }

    /// <summary>
    /// Identificador del estado del contrato
    /// </summary>
    [Column("ID_ESTADO_CONTRATO")]
    public int? IdEstadoContrato { get; set; }

    /// <summary>
    /// Monto del contrato
    /// </summary>
    [Column("CMP_MONTO")]
    public decimal? CmpMonto { get; set; }

    /// <summary>
    /// Forma de pago del contrato
    /// </summary>
    [Column("FORMA_PAGO")]
    public string? FormaPago { get; set; }

    /// <summary>
    /// Identificador del primer pago
    /// </summary>
    [Column("ID_PRIMER_PAGO")]
    public short? IdPrimerPago { get; set; }

    /// <summary>
    /// Tipo de venta realizada
    /// </summary>
    [Column("TIPO_VENTA")]
    public string? TipoVenta { get; set; }

    /// <summary>
    /// Descripción del estado del contrato
    /// </summary>
    [Column("ESTADO_DESCRIPCION")]
    public string? EstadoDescripcion { get; set; }

    /// <summary>
    /// Estado actual del contrato
    /// </summary>
    [Column("ESTADO")]
    public string? Estado { get; set; }

    /// <summary>
    /// Motivo de cancelación del contrato, si aplica
    /// </summary>
    [Column("MOTIVO_CANCELACION")]
    public string? MotivoCancelacion { get; set; }

    /// <summary>
    /// Fecha en que se cargó el registro en el sistema
    /// </summary>
    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }

    /// <summary>
    /// Fecha en que se digitalizó el contrato
    /// </summary>
    [Column("FECHA_DIGITALIZACION")]
    public DateTime? FechaDigitalizacion { get; set; }

    /// <summary>
    /// Identificador único de la sucursal
    /// </summary>
    [Column("ID_SUCURSAL")]
    public short? IdSucursal { get; set; }

    /// <summary>
    /// Nombre de la sucursal
    /// </summary>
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

    /// <summary>
    /// Identificador único del sponsor
    /// </summary>
    [Column("ID_SPONSOR")]
    public short? IdSponsor { get; set; }

    /// <summary>
    /// Nombre del sponsor
    /// </summary>
    [Column("SPONSOR")]
    public string? Sponsor { get; set; }
}