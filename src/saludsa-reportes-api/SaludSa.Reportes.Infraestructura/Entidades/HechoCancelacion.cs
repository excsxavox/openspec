using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_hechos_cancelaciones
/// </summary>
[Table("sl_rp_hechos_cancelaciones")]
public class HechoCancelacion
{
    /// <summary>
    /// Fecha en que se solicitó la cancelación
    /// </summary>
    [Column("FECHA_SOLICITUD")]
    public DateTime? FechaSolicitud { get; set; }

    /// <summary>
    /// Fecha en que se realizó la venta del contrato cancelado
    /// </summary>
    [Column("FECHA_VENTA")]
    public DateTime? FechaVenta { get; set; }

    /// <summary>
    /// Cantidad de cuotas cobradas antes de la cancelación
    /// </summary>
    [Column("CUOTAS_COBRADAS")]
    public long? CuotasCobradas { get; set; }

    /// <summary>
    /// Motivo de la cancelación del contrato
    /// </summary>
    [Column("MOTIVO_CANCELACION")]
    public string? MotivoCancelacion { get; set; }

    /// <summary>
    /// Canal por el cual se realizó la cancelación
    /// </summary>
    [Column("CANAL")]
    public string? Canal { get; set; }

    /// <summary>
    /// Identificador del tipo de cancelación (1=Automática, 2=Retenida)
    /// </summary>
    [Column("ID_TIPO_CANCELACION")]
    public int? IdTipoCancelacion { get; set; }

    /// <summary>
    /// Identificador único del cliente-plan-producto (clave foránea al contrato)
    /// </summary>
    [Column("ID_CLIENTE_PLAN_PRODUCTO")]
    public int? IdClientePlanProducto { get; set; }

    /// <summary>
    /// Identificador único del cliente
    /// </summary>
    [Column("ID_CLIENTE")]
    public int? IdCliente { get; set; }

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
    /// Identificador único del grupo de producto
    /// </summary>
    [Column("ID_GRUPO_PRODUCTO")]
    public short? IdGrupoProducto { get; set; }

    /// <summary>
    /// Identificador del estado del contrato
    /// </summary>
    [Column("ID_ESTADO_CONTRATO")]
    public int? IdEstadoContrato { get; set; }

    /// <summary>
    /// Tipo de venta realizada
    /// </summary>
    [Column("TIPO_VENTA")]
    public string? TipoVenta { get; set; }

    /// <summary>
    /// Indica si la cancelación fue retenida (1) o no (0)
    /// </summary>
    [Column("CMP_RETENIDO")]
    public short? CmpRetenido { get; set; }

    /// <summary>
    /// Fecha en que se cargó el registro en el sistema
    /// </summary>
    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }

    /// <summary>
    /// Columna JSON que contiene atributos dinámicos (región, zona, agencia, etc.) - Códigos para filtrado
    /// </summary>
    [Column("ID_JSON")]
    public string? IdJson { get; set; }

    /// <summary>
    /// Columna JSON que contiene descripciones de atributos dinámicos (región, zona, agencia, etc.) - Descripciones para visualización
    /// </summary>
    [Column("DESCRIPCION_JSON")]
    public string? DescripcionJson { get; set; }

    /// <summary>
    /// Nombre del responsable que procesó la cancelación (ejecutivo call center)
    /// </summary>
    [Column("RESPONSABLE_CANCELACION")]
    public string? ResponsableCancelacion { get; set; }

    /// <summary>
    /// Nombre del sponsor
    /// </summary>
    [Column("SPONSOR")]
    public string? Sponsor { get; set; }

    /// <summary>
    /// Identificación del titular del contrato cancelado
    /// </summary>
    [Column("IDENTIFICACION_TITULAR")]
    public string? IdentificacionTitular { get; set; }

    /// <summary>
    /// Nombre completo del titular del contrato cancelado
    /// </summary>
    [Column("NOMBRE_TITULAR")]
    public string? NombreTitular { get; set; }

    /// <summary>
    /// Observaciones adicionales sobre la cancelación
    /// </summary>
    [Column("OBSERVACIONES")]
    public string? Observaciones { get; set; }

    /// <summary>
    /// Fecha en que se digitalizó el contrato
    /// </summary>
    [Column("FECHA_DIGITALIZACION")]
    public DateTime? FechaDigitalizacion { get; set; }

    /// <summary>
    /// Identificador único del sponsor
    /// </summary>
    [Column("ID_SPONSOR")]
    public short? IdSponsor { get; set; }

    /// <summary>
    /// Número de certificado del contrato cancelado
    /// </summary>
    [Column("NUMERO_CERTIFICADO")]
    public string? NumeroCertificado { get; set; }

    /// <summary>
    /// Nombre del producto
    /// </summary>
    [Column("CMP_PRODUCTO")]
    public string? CmpProducto { get; set; }

    /// <summary>
    /// Nombre del plan de producto
    /// </summary>
    [Column("CMP_PLAN_PRODUCTO")]
    public string? CmpPlanProducto { get; set; }

    /// <summary>
    /// Nombre del grupo de producto
    /// </summary>
    [Column("CMP_NOMBRE_GRUPO_PRODUCTO")]
    public string? CmpNombreGrupoProducto { get; set; }

    /// <summary>
    /// Fecha de inicio de cobertura del contrato
    /// </summary>
    [Column("FECHA_COBERTURA_DESDE")]
    public DateTime? FechaCoberturaDesde { get; set; }

    /// <summary>
    /// Fecha de fin de cobertura del contrato
    /// </summary>
    [Column("FECHA_COBERTURA_HASTA")]
    public DateTime? FechaCoberturaHasta { get; set; }

    /// <summary>
    /// Identificador único del vendedor
    /// </summary>
    [Column("ID_VENDEDOR")]
    public short? IdVendedor { get; set; }

    /// <summary>
    /// Identificación del vendedor que realizó la venta
    /// </summary>
    [Column("IDENTIFICACION_VENDEDOR")]
    public string? IdentificacionVendedor { get; set; }

    /// <summary>
    /// Nombre completo del vendedor que realizó la venta
    /// </summary>
    [Column("NOMBRE_VENDEDOR")]
    public string? NombreVendedor { get; set; }

    /// <summary>
    /// Estado actual del contrato
    /// </summary>
    [Column("ESTADO")]
    public string? Estado { get; set; }

    /// <summary>
    /// Fecha de registro de la cancelación
    /// </summary>
    [Column("FECHA_REGISTRO")]
    public DateTime? FechaRegistro { get; set; }

    /// <summary>
    /// Propiedad mapeada del JSON para uso en lógica de negocio (no mapeada directamente por EF como columna)
    /// </summary>
    [NotMapped]
    public Dictionary<string, object>? jsonDictionary { get; set; }
}

