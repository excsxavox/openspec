using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_dim_ejecutivos
/// </summary>
[Table("sl_rp_dim_ejecutivos")]
public class DimEjecutivo
{
    [Column("ID_VENDEDOR")]
    public short? IdVendedor { get; set; }

    [Column("CMP_IDENTIFICACION_USUARIO")]
    public string? CmpIdentificacionUsuario { get; set; }

    [Column("CMP_NICK_USUARIO")]
    public string? CmpNickUsuario { get; set; }

    [Column("CMP_NOMBRE_USUARIO")]
    public string? CmpNombreUsuario { get; set; }

    [Column("CMP_PERFIL")]
    public string? CmpPerfil { get; set; }

    [Column("ID_AGENCIA")]
    public short? IdAgencia { get; set; }

    [Column("CMP_SUPERVISOR")]
    public short? CmpSupervisor { get; set; }

    [Column("ID_EMPRESA_USUARIO")]
    public short? IdEmpresaUsuario { get; set; }

    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }
}

