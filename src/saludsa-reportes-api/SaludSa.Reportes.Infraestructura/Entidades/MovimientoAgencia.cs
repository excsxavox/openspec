using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_movimiento_agencias
/// </summary>
[Table("sl_rp_movimiento_agencias")]
public class MovimientoAgencia
{
    [Column("ID_SPONSOR")]
    public short? IdSponsor { get; set; }

    [Column("SPONSOR")]
    public string? Sponsor { get; set; }

    [Column("ID_AGENCIA")]
    public short? IdAgencia { get; set; }

    [Column("NOMBRE_AGENCIA")]
    public string? NombreAgencia { get; set; }

    [Column("ID_VENDEDOR")]
    public short? IdVendedor { get; set; }

    [Column("IDENTIFICACION_VENDEDOR")]
    public string? IdentificacionVendedor { get; set; }

    [Column("NOMBRE_VENDEDOR")]
    public string? NombreVendedor { get; set; }

    [Column("ID_PERFIL")]
    public short? IdPerfil { get; set; }

    [Column("PERFIL")]
    public string? Perfil { get; set; }

    [Column("ID_USUARIO_HISTORICO")]
    public int? IdUsuarioHistorico { get; set; }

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

    [Column("FECHA_ENTRADA")]
    public DateTime? FechaEntrada { get; set; }

    [Column("FECHA_SALIDA")]
    public DateTime? FechaSalida { get; set; }

    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }
}
