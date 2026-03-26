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
    /// Identificación del titular del contrato
    /// </summary>
    [Column("IDENTIFICACION_TITULAR")]
    public string? IdentificacionTitular { get; set; }

    /// <summary>
    /// Nombre completo del titular del contrato
    /// </summary>
    [Column("NOMBRE_TITULAR")]
    public string? NombreTitular { get; set; }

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
    /// Cantidad de cuotas cobradas del contrato
    /// </summary>
    [Column("CUOTAS_COBRADAS")]
    public long? CuotasCobradas { get; set; }

    /// <summary>
    /// Fecha del primer pago realizado
    /// </summary>
    [Column("FECHA_PRIMER_PAGO")]
    public DateTime? FechaPrimerPago { get; set; }

    /// <summary>
    /// Fecha del último pago realizado
    /// </summary>
    [Column("FECHA_ULTIMO_PAGO")]
    public DateTime? FechaUltimoPago { get; set; }

    /// <summary>
    /// Número de citas registradas
    /// </summary>
    [Column("NUM_CITAS")]
    public long? NumCitas { get; set; }

    /// <summary>
    /// Motivo de cancelación del contrato, si aplica
    /// </summary>
    [Column("MOTIVO_CANCELACION")]
    public string? MotivoCancelacion { get; set; }

    /// <summary>
    /// Identificación del contratante (puede ser diferente del titular)
    /// </summary>
    [Column("IDENTIFICACION_CONTRATANTE")]
    public string? IdentificacionContratante { get; set; }

    /// <summary>
    /// Nombre completo del contratante (puede ser diferente del titular)
    /// </summary>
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

    /// <summary>
    /// Identificador único del producto
    /// </summary>
    [Column("ID_PRODUCTO")]
    public int? IdProducto { get; set; }

    /// <summary>
    /// Nombre del producto
    /// </summary>
    [Column("CMP_PRODUCTO")]
    public string? CmpProducto { get; set; }

    /// <summary>
    /// Identificador único del plan de producto
    /// </summary>
    [Column("ID_PLAN_PRODUCTO")]
    public int? IdPlanProducto { get; set; }

    /// <summary>
    /// Nombre del plan de producto
    /// </summary>
    [Column("PLAN")]
    public string? Plan { get; set; }

    /// <summary>
    /// Identificador único del grupo de producto
    /// </summary>
    [Column("ID_GRUPO_PRODUCTO")]
    public short? IdGrupoProducto { get; set; }

    /// <summary>
    /// Nombre del grupo de producto
    /// </summary>
    [Column("CMP_NOMBRE_GRUPO_PRODUCTO")]
    public string? CmpNombreGrupoProducto { get; set; }

    /// <summary>
    /// Fecha en que se cargó el registro en el sistema
    /// </summary>
    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }

    /// <summary>
    /// Estado actual de la cuota
    /// </summary>
    [Column("ESTADO")]
    public string? Estado { get; set; }

    /// <summary>
    /// Fecha de vigencia del registro
    /// </summary>
    [Column("FECHA_VIGENCIA")]
    public DateTime? FechaVigencia { get; set; }
}
