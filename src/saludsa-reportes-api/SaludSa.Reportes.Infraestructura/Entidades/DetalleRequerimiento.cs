using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_requerimientos de Microsoft Fabric
/// </summary>
[Table("sl_rp_requerimientos")]
public class DetalleRequerimiento
{
    [Column("SOLICITUD")]
    public int? Solicitud { get; set; }

    [Column("TIPO_SOLICITUD")]
    public string? TipoSolicitud { get; set; }

    [Column("ESTADO")]
    public string? Estado { get; set; }

    [Column("ID_ESTADO")]
    public short? IdEstado { get; set; }

    [Column("ID_TIPO_EVENTO")]
    public short? IdTipoEvento { get; set; }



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
    public short? IdGestorSolicitud { get; set; }

    [Column("GESTOR_SOLICITUD")]
    public string? GestorSolicitud { get; set; }

    [Column("OBSERVACION")]
    public string? Observacion { get; set; }

    [Column("OBSERVACION_FECHA_USUARIO")]
    public string? ObservacionFechaUsuario { get; set; }

    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }

    [Column("ID_CLIENTE")]
    public int? IdCliente { get; set; }

    [Column("IDENTIFICACION_TITULAR")]
    public string? IdentificacionTitular { get; set; }

    [Column("NOMBRE_TUTULAR")]
    public string? NombreTutular { get; set; }

    [Column("ID_PLAN")]
    public int? IdPlan { get; set; }

    [Column("PLAN")]
    public string? Plan { get; set; }

    [Column("ID_PRODUCTO")]
    public int? IdProducto { get; set; }

    [Column("PRODUCTO")]
    public string? Producto { get; set; }

    /// <summary>
    /// La tabla sl_rp_requerimientos no incluye ID_JSON ni DESCRIPCION_JSON.
    /// Si en el futuro se agregan estas columnas a la tabla, descomentar y configurar en ReportesDbContext.
    /// </summary>
    [NotMapped]
    public string? IdJson { get; set; }

    /// <summary>
    /// La tabla sl_rp_requerimientos no incluye DESCRIPCION_JSON.
    /// </summary>
    [NotMapped]
    public string? DescripcionJson { get; set; }
}
