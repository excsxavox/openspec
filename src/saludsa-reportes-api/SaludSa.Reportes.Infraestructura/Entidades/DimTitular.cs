using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_dim_titulares
/// </summary>
[Table("sl_rp_dim_titulares")]
public class DimTitular
{
    [Column("ID_CLIENTE_PLAN_PRODUCTO")]
    public int? IdClientePlanProducto { get; set; }

    [Column("TITULAR_IDENTIFICACION")]
    public string? CedulaTitularPagador { get; set; }

    [Column("TITULAR_NOMBRE")]
    public string? TitularPagador { get; set; }

    [Column("TITULAR_TIPO_IDENTIFICACION")]
    public short? TitularTipoIdentificacion { get; set; }

    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }
}

