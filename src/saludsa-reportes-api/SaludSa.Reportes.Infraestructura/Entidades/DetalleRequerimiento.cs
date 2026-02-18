using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_requerimientos de Microsoft Fabric
/// </summary>
[Table("sl_rp_requerimientos")]
public class DetalleRequerimiento
{
    [Column("SOLICITUD")]
    public Guid? Solicitud { get; set; }

    [Column("TIPO_SOLICITUD")]
    public string? TipoSolicitud { get; set; }

    [Column("ESTADO")]
    public string? Estado { get; set; }

    [Column("ID_ESTADO")]
    public string? IdEstado { get; set; }

    [Column("ID_TIPO_EVENTO")]
    public string? IdTipoEvento { get; set; }

    [Column("ID_SOLICITANTE")]
    public string? IdSolicitante { get; set; }

    [Column("IDENTIFICACION_SOLICITANTE")]
    public string? IdentificacionSolicitante { get; set; }

    [Column("NOMBRE_SOLICITANTE")]
    public string? NombreSolicitante { get; set; }

    [Column("TELEFONO_SOLICITANTE")]
    public string? TelefonoSolicitante { get; set; }

    [Column("RELACION_TITULAR")]
    public string? RelacionTitular { get; set; }

    [Column("ID_SPONSOR")]
    public short? IdSponsor { get; set; }

    [Column("SPONSOR")]
    public string? Sponsor { get; set; }

    [Column("FECHA_NOTIFICACION_REQUERIMIENTO")]
    public DateTime? FechaNotificacionRequerimiento { get; set; }

    [Column("ID_GESTOR_SOLICITUD")]
    public Guid? IdGestorSolicitud { get; set; }

    [Column("GESTOR_SOLICITUD")]
    public string? GestorSolicitud { get; set; }

    [Column("OBSERVACION")]
    public string? Observacion { get; set; }

    [Column("OBSERVACION_FECHA_USUARIO")]
    public string? ObservacionFechaUsuario { get; set; }

    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }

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

    /// <summary>
    /// Propiedad mapeada del JSON para uso en lógica de negocio (no mapeada directamente por EF como columna)
    /// </summary>
    [NotMapped]
    public Dictionary<string, object>? JsonDictionary { get; set; }
}
