using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_siniestros
/// </summary>
[Table("sl_rp_siniestros_2")]
public class DetalleSiniestro
{
    [Column("NUMERO_SINIESTRO")]
    public string? NumeroSiniestro { get; set; }

    [Column("ID_SPONSOR")]
    public short? IdSponsor { get; set; }

    [Column("SPONSOR")]
    public string? Sponsor { get; set; }

    [Column("POLIZA")]
    public int? Poliza { get; set; }

    [Column("PRODUCTO")]
    public string? Producto { get; set; }

    [Column("ID_GRUPO_PRODUCTO")]
    public short? IdGrupoProducto { get; set; }

    [Column("GRUPO_PRODUCTO")]
    public string? GrupoProducto { get; set; }

    [Column("PLAN")]
    public string? Plan { get; set; }

    [Column("PROVINCIA_SINIESTRO")]
    public string? ProvinciaSiniestro { get; set; }

    [Column("CIUDAD_SINIESTRO")]
    public string? CiudadSiniestro { get; set; }

    [Column("NUMERO_CERTIFICADO")]
    public string? NumeroCertificado { get; set; }

    [Column("IDENTIFICACION_TITULAR")]
    public string? IdentificacionTitular { get; set; }

    [Column("NOMBRE_TITULAR")]
    public string? NombreTitular { get; set; }

    [Column("FECHA_NOTIFICACION_SINIESTRO")]
    public DateTime? FechaNotificacionSiniestro { get; set; }

    [Column("FECHA_SINIESTRO")]
    public DateTime? FechaSiniestro { get; set; }

    [Column("TIPO_COBERTURA")]
    public string? TipoCobertura { get; set; }

    [Column("COBERTURA")]
    public string? Cobertura { get; set; }

    [Column("DIAGNOSTICO")]
    public string? Diagnostico { get; set; }

    [Column("NUMERO_LIQUIDACION")]
    public string? NumeroLiquidacion { get; set; }

    [Column("FECHA_ENTREGA_DOCUMENTOS")]
    public DateTime? FechaEntregaDocumentos { get; set; }

    [Column("VALOR_SINIESTRO")]
    public decimal? ValorSiniestro { get; set; }

    [Column("DEDUCIBLE")]
    public decimal? Deducible { get; set; }

    [Column("VALOR_A_PAGAR")]
    public decimal? ValorAPagar { get; set; }

    [Column("VALOR_PAGADO")]
    public decimal? ValorPagado { get; set; }

    [Column("VALOR_PENDIENTE_DE_PAGO")]
    public decimal? ValorPendienteDePago { get; set; }

    [Column("ESTADO_SINIESTRO")]
    public string? EstadoSiniestro { get; set; }

    [Column("FECHA_ULTIMO_PAGO")]
    public DateTime? FechaUltimoPago { get; set; }

    [Column("NUMERO_DIAS_ASEGURADORA")]
    public string? NumeroDiasAseguradora { get; set; }

    [Column("NOMBRE_ASEGURADORA")]
    public string? NombreAseguradora { get; set; }

    /// <summary>
    /// Columna JSON que contiene atributos dinámicos (región, área, sucursal, etc.) - Códigos para filtrado
    /// </summary>
    [Column("ID_JSON")]
    public string? IdJson { get; set; }

    /// <summary>
    /// Columna JSON que contiene descripciones de atributos dinámicos (región, área, sucursal, etc.) - Descripciones para visualización
    /// </summary>
    [Column("DESCRIPCION_JSON")]
    public string? DescripcionJson { get; set; }

    [Column("IDENTIFICACION_CONTRATANTE")]
    public string? IdentificacionContratante { get; set; }

    [Column("NOMBRE_CONTRATANTE")]
    public string? NombreContratante { get; set; }

    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }

    /// <summary>
    /// ID(s) de estado del siniestro. En la base puede ser un valor o varios separados por coma (ej. "3,2").
    /// </summary>
    [Column("ID_ESTADO_SINIESTRO")]
    public string? IdEstadoSiniestro { get; set; }

    [Column("FECHA_INGRESO_RECLAMO")]
    public DateTime? FechaIngresoReclamo { get; set; }

    /// <summary>
    /// Propiedad mapeada del JSON para uso en lógica de negocio (no mapeada directamente por EF como columna)
    /// </summary>
    [NotMapped]
    public Dictionary<string, object>? JsonDictionary { get; set; }
}
