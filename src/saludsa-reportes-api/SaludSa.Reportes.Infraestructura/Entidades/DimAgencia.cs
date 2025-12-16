using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_dim_agencias
/// </summary>
[Table("sl_rp_dim_agencias")]
public class DimAgencia
{
    [Column("ID_AGENCIA")]
    public short? IdAgencia { get; set; }

    [Column("NOMBRE_AGENCIA")]
    public string? NombreAgencia { get; set; }

    [Column("ID_ZONA_SUCURSAL_PADRE")]
    public short? IdZonaSucursalPadre { get; set; }

    [Column("ID_EMPRESA")]
    public short? IdEmpresa { get; set; }

    [Column("NOMBRE_EMPRESA")]
    public string? NombreEmpresa { get; set; }

    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }
}

