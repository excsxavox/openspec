using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_alertas_cancelaciones_asesor
/// Nota: Las propiedades se asignan automáticamente por Entity Framework Core al deserializar desde la base de datos.
/// SonarQube puede marcar estas propiedades como "no usadas" pero son requeridas para el mapeo de datos.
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

    [Column("NUMERO_VENTAS")]
    public long? NumeroVentas { get; set; }

    [Column("NUMERO_CANCELACIONES_CON_0_2")]
    public long? NumeroCancelacionesCon02 { get; set; }

    [Column("PORCENTAJE_CANCELACIONES_CON_0_2")]
    public string? PorcentajeCancelacionesCon02 { get; set; }

    [Column("NUMERO_CANCELACIONES_CON_3_MAS")]
    public long? NumeroCancelacionesCon3Mas { get; set; }

    [Column("PORCENTAJE_CANCELACIONES_CON_3_MAS")]
    public string? PorcentajeCancelacionesCon3Mas { get; set; }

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

    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }
}
