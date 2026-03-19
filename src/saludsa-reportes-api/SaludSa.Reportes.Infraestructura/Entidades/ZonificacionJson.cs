using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_zonificacion_json en LAKEHOUSE_NEXSA.
/// Usada para el join compuesto (ID_AGENCIA, ID_EMPRESA) en el reporte de cancelaciones por vendedor.
/// </summary>
[Table("sl_zonificacion_json")]
[SuppressMessage(
    "Major Code Smell",
    "S1144:Unused private types or members should be removed",
    Justification = "Las propiedades son usadas por Entity Framework Core para deserialización desde la base de datos.")]
[SuppressMessage(
    "Major Code Smell",
    "S3459:Unassigned members should be removed",
    Justification = "Las propiedades se asignan mediante Entity Framework Core al leer datos desde la base de datos.")]
public class ZonificacionJson
{
    [Column("ID_ZONA_SUCURSAL_HOJA")]
    public short? IdZonaSucursalHoja { get; set; }

    [Column("ID_EMPRESA")]
    public short? IdEmpresa { get; set; }

    [Column("ZONIFICACION_JSON")]
    public string? ZonificacionJsonCol { get; set; }

    [Column("ZONIFICACION_DESCRIPCION_JSON")]
    public string? ZonificacionDescripcionJson { get; set; }
}
