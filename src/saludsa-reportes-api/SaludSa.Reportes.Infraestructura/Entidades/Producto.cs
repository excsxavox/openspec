using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_asb_producto en LAKEHOUSE_NEXSA.
/// Usada para el join PlanProducto → Empresa/Grupo en el reporte de cancelaciones por vendedor.
/// </summary>
[Table("sl_asb_producto")]
[SuppressMessage(
    "Major Code Smell",
    "S1144:Unused private types or members should be removed",
    Justification = "Las propiedades son usadas por Entity Framework Core para deserialización desde la base de datos.")]
[SuppressMessage(
    "Major Code Smell",
    "S3459:Unassigned members should be removed",
    Justification = "Las propiedades se asignan mediante Entity Framework Core al leer datos desde la base de datos.")]
public class Producto
{
    [Column("ID_PRODUCTO")]
    public int IdProducto { get; set; }

    [Column("ID_EMPRESA")]
    public short? IdEmpresa { get; set; }

    [Column("ID_GRUPO_PRODUCTO")]
    public short? IdGrupoProducto { get; set; }

    [Column("CMP_PRODUCTO")]
    public string? CmpProducto { get; set; }
}
