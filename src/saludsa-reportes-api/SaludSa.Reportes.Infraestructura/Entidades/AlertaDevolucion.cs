using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_alertas_devoluciones
/// Nota: Las propiedades se asignan automáticamente por Entity Framework Core al deserializar desde la base de datos.
/// SonarQube puede marcar estas propiedades como "no usadas" pero son requeridas para el mapeo de datos.
/// </summary>
[Table("sl_rp_alertas_devoluciones")]
[SuppressMessage(
    "Major Code Smell",
    "S1144:Unused private types or members should be removed",
    Justification = "Las propiedades son usadas por Entity Framework Core para deserialización desde la base de datos.")]
[SuppressMessage(
    "Major Code Smell",
    "S3459:Unassigned members should be removed",
    Justification = "Las propiedades se asignan mediante Entity Framework Core al leer datos desde la base de datos.")]
public class AlertaDevolucion
{
    [Column("ID_SPONSOR")]
    public short? IdSponsor { get; set; }

    [Column("SPONSOR")]
    public string? Sponsor { get; set; }

    [Column("ID_TITULAR")]
    public int? IdTitular { get; set; }

    [Column("IDENTIFICACION_TITULAR")]
    public string? IdentificacionTitular { get; set; }

    [Column("NOMBRE_TITULAR")]
    public string? NombreTitular { get; set; }

    [Column("VALORES_DEVUELTOS")]
    public decimal? ValoresDevueltos { get; set; }

    [Column("ESTADO")]
    public string? Estado { get; set; }

    [Column("FECHA_CANCELACION")]
    public DateTime? FechaCancelacion { get; set; }

    /// <summary>
    /// Fecha del pago de la devolución
    /// </summary>
    [Column("FECHA_PAGO")]
    public DateTime? FechaPago { get; set; }

    /// <summary>
    /// Monto de la devolución
    /// </summary>
    [Column("MONTO")]
    public decimal? Monto { get; set; }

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

    [Column("FECHA_ULTIMA_DEVOLUCION")]
    public string? FechaUltimaDevolucion { get; set; }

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

    [Column("ID_PLAN")]
    public int? IdPlan { get; set; }

    [Column("PLAN")]
    public string? Plan { get; set; }

    [Column("ID_CLIENTE_PLAN_PRODUCTO")]
    public int? IdClientePlanProducto { get; set; }

    [Column("ID_GRUPO_PRODUCTO")]
    public short? IdGrupoProducto { get; set; }

    [Column("GRUPO_PRODUCTO")]
    public string? GrupoProducto { get; set; }

    /// <summary>
    /// Identificador único del producto
    /// </summary>
    [Column("ID_PRODUCTO")]
    public int? IdProducto { get; set; }

    /// <summary>
    /// Nombre del producto
    /// </summary>
    [Column("PRODUCTO")]
    public string? Producto { get; set; }

    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }
}
