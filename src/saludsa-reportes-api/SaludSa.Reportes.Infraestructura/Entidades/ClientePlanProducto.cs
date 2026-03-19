using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_asb_cliente_plan_producto en LAKEHOUSE_NEXSA.
/// Usada para obtener CMP_FECHA_CANCELACION en el reporte de devoluciones
/// y como base de ventas en el reporte de cancelaciones por vendedor.
/// La referencia cross-database se resuelve mediante CrossDatabaseTableInterceptor.
/// </summary>
[SuppressMessage(
    "Major Code Smell",
    "S1144:Unused private types or members should be removed",
    Justification = "Las propiedades son usadas por Entity Framework Core para deserialización desde la base de datos.")]
[SuppressMessage(
    "Major Code Smell",
    "S3459:Unassigned members should be removed",
    Justification = "Las propiedades se asignan mediante Entity Framework Core al leer datos desde la base de datos.")]
public class ClientePlanProducto
{
    [Column("ID_CLIENTE_PLAN_PRODUCTO")]
    public int IdClientePlanProducto { get; set; }

    [Column("CMP_FECHA_CANCELACION")]
    public DateTime? CmpFechaCancelacion { get; set; }

    /// <summary>
    /// Fecha de vigencia del contrato; se usa para filtrar ventas por período en cancelaciones por vendedor.
    /// </summary>
    [Column("FECHA_VIGENCIA")]
    public DateTime? FechaVigencia { get; set; }

    /// <summary>
    /// Identificador del detalle del plan; se usa para join con sl_asb_plan_detalle.
    /// </summary>
    [Column("ID_PLAN_DETALLE")]
    public int? IdPlanDetalle { get; set; }

    /// <summary>
    /// Identificador del vendedor; se usa para join con sl_sad_usuario.
    /// </summary>
    [Column("ID_VENDEDOR")]
    public short? IdVendedor { get; set; }

    /// <summary>
    /// Identificador de la agencia/sucursal; se usa para join con sl_svo_zona_sucursal.
    /// </summary>
    [Column("ID_AGENCIA")]
    public short? IdAgencia { get; set; }
}
