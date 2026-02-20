using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_dim_ejecutivos
/// </summary>
[Table("sl_rp_dim_ejecutivos")]
public class DimEjecutivo
{
    /// <summary>
    /// Identificador único del vendedor/ejecutivo
    /// </summary>
    [Column("ID_VENDEDOR")]
    public short? IdVendedor { get; set; }

    /// <summary>
    /// Identificación del ejecutivo/vendedor
    /// </summary>
    [Column("CMP_IDENTIFICACION_USUARIO")]
    public string? CedulaEjecutivo { get; set; }

    /// <summary>
    /// Nick o nombre de usuario del ejecutivo en el sistema del sponsor
    /// </summary>
    [Column("CMP_NICK_USUARIO")]
    public string? EjecutivoSponsor { get; set; }

    /// <summary>
    /// Nombre completo del usuario/ejecutivo
    /// </summary>
    [Column("CMP_NOMBRE_USUARIO")]
    public string? CmpNombreUsuario { get; set; }

    /// <summary>
    /// Perfil o cargo del ejecutivo (vendedor, supervisor, etc.)
    /// </summary>
    [Column("CMP_PERFIL")]
    public string? CargoEjecutivo { get; set; }

    /// <summary>
    /// Identificador único de la agencia a la que pertenece el ejecutivo
    /// </summary>
    [Column("ID_AGENCIA")]
    public short? IdAgencia { get; set; }

    /// <summary>
    /// Identificador del supervisor del ejecutivo
    /// </summary>
    [Column("CMP_SUPERVISOR")]
    public short? CmpSupervisor { get; set; }

    /// <summary>
    /// Identificador único de la empresa del usuario
    /// </summary>
    [Column("ID_EMPRESA_USUARIO")]
    public short? IdEmpresaUsuario { get; set; }

    /// <summary>
    /// Fecha en que se cargó el registro en el sistema
    /// </summary>
    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }
}
