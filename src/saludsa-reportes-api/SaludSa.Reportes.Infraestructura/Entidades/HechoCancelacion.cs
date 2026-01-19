using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_hechos_cancelaciones
/// </summary>
[Table("sl_rp_hechos_cancelaciones")]
public class HechoCancelacion
{
    [Column("FECHA_SOLICITUD")]
    public DateTime? FechaSolicitud { get; set; }

    [Column("FECHA_VENTA")]
    public DateTime? FechaVenta { get; set; }

    [Column("CUOTAS_COBRADAS")]
    public long? CuotasCobradas { get; set; }

    [Column("MOTIVO_CANCELACION")]
    public string? MotivoCancelacion { get; set; }

    [Column("CANAL")]
    public string? Canal { get; set; }

    [Column("ID_TIPO_CANCELACION")]
    public int? IdTipoCancelacion { get; set; }

    [Column("ID_CLIENTE_PLAN_PRODUCTO")]
    public int? IdClientePlanProducto { get; set; }

    [Column("ID_CLIENTE")]
    public int? IdCliente { get; set; }

    [Column("ID_PRODUCTO")]
    public int? IdProducto { get; set; }

    [Column("ID_PLAN_PRODUCTO")]
    public int? IdPlanProducto { get; set; }

    [Column("ID_GRUPO_PRODUCTO")]
    public short? IdGrupoProducto { get; set; }

    [Column("ID_ESTADO_CONTRATO")]
    public int? IdEstadoContrato { get; set; }

    [Column("TIPO_VENTA")]
    public string? TipoVenta { get; set; }

    [Column("CMP_RETENIDO")]
    public short? CmpRetenido { get; set; }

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

    [Column("RESPONSABLE_CANCELACION")]
    public string? ResponsableCancelacion { get; set; }

    [Column("SPONSOR")]
    public string? Sponsor { get; set; }

    [Column("IDENTIFICACION_TITULAR")]
    public string? IdentificacionTitular { get; set; }

    [Column("NOMBRE_TITULAR")]
    public string? NombreTitular { get; set; }

    [Column("OBSERVACIONES")]
    public string? Observaciones { get; set; }

    [Column("FECHA_DIGITALIZACION")]
    public DateTime? FechaDigitalizacion { get; set; }

    [Column("ID_SPONSOR")]
    public short? IdSponsor { get; set; }

    [Column("NUMERO_CERTIFICADO")]
    public string? NumeroCertificado { get; set; }

    [Column("CMP_PRODUCTO")]
    public string? CmpProducto { get; set; }

    [Column("CMP_PLAN_PRODUCTO")]
    public string? CmpPlanProducto { get; set; }

    [Column("CMP_NOMBRE_GRUPO_PRODUCTO")]
    public string? CmpNombreGrupoProducto { get; set; }

    [Column("FECHA_COBERTURA_DESDE")]
    public DateTime? FechaCoberturaDesde { get; set; }

    [Column("FECHA_COBERTURA_HASTA")]
    public DateTime? FechaCoberturaHasta { get; set; }

    [Column("ID_VENDEDOR")]
    public short? IdVendedor { get; set; }

    [Column("IDENTIFICACION_VENDEDOR")]
    public string? IdentificacionVendedor { get; set; }

    [Column("NOMBRE_VENDEDOR")]
    public string? NombreVendedor { get; set; }

    [Column("ESTADO")]
    public string? Estado { get; set; }

    [Column("FECHA_REGISTRO")]
    public DateTime? FechaRegistro { get; set; }

    /// <summary>
    /// Propiedad mapeada del JSON para uso en lógica de negocio (no mapeada directamente por EF como columna)
    /// </summary>
    [NotMapped]
    public Dictionary<string, object>? jsonDictionary { get; set; }
}

