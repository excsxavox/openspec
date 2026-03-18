using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_sad_usuario en LAKEHOUSE_NEXSA.
/// Usada para el join CPP → Vendedor en el reporte de cancelaciones por vendedor.
/// </summary>
[Table("sl_sad_usuario")]
[SuppressMessage(
    "Major Code Smell",
    "S1144:Unused private types or members should be removed",
    Justification = "Las propiedades son usadas por Entity Framework Core para deserialización desde la base de datos.")]
[SuppressMessage(
    "Major Code Smell",
    "S3459:Unassigned members should be removed",
    Justification = "Las propiedades se asignan mediante Entity Framework Core al leer datos desde la base de datos.")]
public class Usuario
{
    [Column("ID_USUARIO")]
    public short IdUsuario { get; set; }

    [Column("CMP_IDENTIFICACION_USUARIO")]
    public string? CmpIdentificacionUsuario { get; set; }

    [Column("CMP_NICK_USUARIO")]
    public string? CmpNickUsuario { get; set; }
}
