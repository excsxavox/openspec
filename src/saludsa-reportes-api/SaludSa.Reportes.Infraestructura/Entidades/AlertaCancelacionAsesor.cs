using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa una fila de la tabla sl_rp_alertas_cancelaciones_asesor (datos a nivel de cancelación).
/// Las estadísticas agregadas (NUMERO_VENTAS, NUMERO_CANCELACIONES_CON_0_2, etc.) se calculan en la consulta con GROUP BY.
/// </summary>
[Table("sl_rp_alertas_cancelaciones_asesor")]
[SuppressMessage(
    "Major Code Smell",
    "S1144:Unused private types or members should be removed",
    Justification = "Las propiedades son usadas por Entity Framework Core para deserialización desde la base de datos.")]
[SuppressMessage(
    "Major Code Smell",
    "S3459:Unassigned members should be removed",
    Justification = "Las propiedades se asignan mediante Entity Framework Core al leer datos desde la base de datos.")]
public class AlertaCancelacionAsesor
{
    [Column("ID_SPONSOR")]
    public short? IdSponsor { get; set; }

    [Column("SPONSOR")]
    public string? Sponsor { get; set; }

    [Column("ID_PLAN")]
    public int? IdPlan { get; set; }

    [Column("PLAN")]
    public string? Plan { get; set; }

    [Column("ID_GRUPO_PRODUCTO")]
    public short? IdGrupoProducto { get; set; }

    [Column("GRUPO_PRODUCTO")]
    public string? GrupoProducto { get; set; }

    [Column("ID_VENDEDOR")]
    public short? IdVendedor { get; set; }

    [Column("IDENTIFICACION_VENDEDOR")]
    public string? IdentificacionVendedor { get; set; }

    [Column("NOMBRE_VENDEDOR")]
    public string? NombreVendedor { get; set; }

    [Column("ID_SUCURSAL")]
    public short? IdSucursal { get; set; }

    [Column("SUCURSAL")]
    public string? Sucursal { get; set; }

    /// <summary>
    /// Fecha de vigencia del contrato; se usa para filtrar por período (DESDE/HASTA).
    /// </summary>
    [Column("FECHA_VIGENCIA")]
    public DateTime? FechaVigencia { get; set; }

    /// <summary>
    /// Categoría de cancelación: '0-2 CUOTAS' o '3+ CUOTAS'; se usa para agregar NUMERO_CANCELACIONES_CON_0_2 y NUMERO_CANCELACIONES_CON_3_MAS.
    /// </summary>
    [Column("CATEGORIA_CANCELACION")]
    public string? CategoriaCancelacion { get; set; }

    /// <summary>
    /// Identificador del cliente plan producto; se usa para LEFT JOIN con ventas en el reporte de cancelaciones por vendedor.
    /// </summary>
    [Column("ID_CLIENTE_PLAN_PRODUCTO")]
    public int? IdClientePlanProducto { get; set; }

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
}
