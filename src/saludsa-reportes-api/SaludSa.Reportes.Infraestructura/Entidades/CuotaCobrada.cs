using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_cuotas_cobradas
/// Nota: Las propiedades se asignan automáticamente por Entity Framework Core al deserializar desde la base de datos.
/// SonarQube puede marcar estas propiedades como "no usadas" pero son requeridas para el mapeo de datos.
/// </summary>
[Table("sl_rp_cuotas_cobradas")]
[SuppressMessage(
    "Major Code Smell",
    "S1144:Unused private types or members should be removed",
    Justification = "Las propiedades son usadas por Entity Framework Core para deserialización desde la base de datos.")]
[SuppressMessage(
    "Major Code Smell",
    "S3459:Unassigned members should be removed",
    Justification = "Las propiedades se asignan mediante Entity Framework Core al leer datos desde la base de datos.")]
public class CuotaCobrada
{
    [Column("ID_SPONSOR")]
    public short? IdSponsor { get; set; }

    [Column("SPONSOR")]
    public string? Sponsor { get; set; }

    [Column("ID_SUCURSAL")]
    public short? IdSucursal { get; set; }

    [Column("SUCURSAL")]
    public string? Sucursal { get; set; }

    [Column("FECHA_COBERTURA_DESDE")]
    public DateTime? FechaCoberturaDesde { get; set; }

    [Column("FECHA_COBERTURA_HASTA")]
    public DateTime? FechaCoberturaHasta { get; set; }

    [Column("IDENTIFICACION_TITULAR")]
    public string? IdentificacionTitular { get; set; }

    [Column("NOMBRE_TITULAR")]
    public string? NombreTitular { get; set; }

    [Column("IDENTIFICACION_VENDEDOR")]
    public string? IdentificacionVendedor { get; set; }

    [Column("NOMBRE_VENDEDOR")]
    public string? NombreVendedor { get; set; }

    [Column("CUOTAS_COBRADAS")]
    public long? CuotasCobradas { get; set; }

    [Column("FECHA_PRIMER_PAGO")]
    public DateTime? FechaPrimerPago { get; set; }

    [Column("FECHA_ULTIMO_PAGO")]
    public DateTime? FechaUltimoPago { get; set; }

    [Column("NUM_CITAS")]
    public long? NumCitas { get; set; }

    [Column("MOTIVO_CANCELACION")]
    public string? MotivoCancelacion { get; set; }

    [Column("IDENTIFICACION_CONTRATANTE")]
    public string? IdentificacionContratante { get; set; }

    [Column("NOMBRE_CONTRATANTE")]
    public string? NombreContratante { get; set; }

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

    [Column("ID_PRODUCTO")]
    public int? IdProducto { get; set; }

    [Column("CMP_PRODUCTO")]
    public string? CmpProducto { get; set; }

    [Column("ID_PLAN_PRODUCTO")]
    public int? IdPlanProducto { get; set; }

    [Column("PLAN")]
    public string? Plan { get; set; }

    [Column("ID_GRUPO_PRODUCTO")]
    public short? IdGrupoProducto { get; set; }

    [Column("CMP_NOMBRE_GRUPO_PRODUCTO")]
    public string? CmpNombreGrupoProducto { get; set; }

    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }
}
