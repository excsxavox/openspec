namespace SaludSa.Ventas.Core.ZonificacionVenta.Entidades;

/// <summary>
/// Entidad que representa la zonificación de venta
/// Relaciona un lugar con un usuario para asignar zonas de venta
/// </summary>
public class ZonificacionVenta
{
    public Guid IdZonificacionVenta { get; set; }
    public Guid IdLugar { get; set; }
    public Guid IdUsuario { get; set; }
    public bool Activo { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime FechaModificacion { get; set; }
    public DateTime? FechaEliminacion { get; set; }
    public string UsuarioCreacion { get; set; } = string.Empty;
    public string UsuarioModificacion { get; set; } = string.Empty;
    public string? UsuarioEliminacion { get; set; }
    public Guid IdCompania { get; set; }

    /// <summary>
    /// Identificador del perfil asociado a la zonificación de venta, cuando aplique.
    /// </summary>
    public Guid? IdPerfil { get; set; }

    /// <summary>
    /// Código del perfil asociado a la zonificación de venta, cuando aplique.
    /// </summary>
    public string? CodigoPerfil { get; set; }

    /// <summary>
    /// Fecha de inicio del intervalo de cambio relacionado con el perfil o la asignación.
    /// </summary>
    public DateTime? FechaInicioCambio { get; set; }

    /// <summary>
    /// Fecha de fin del intervalo de cambio relacionado con el perfil o la asignación.
    /// </summary>
    public DateTime? FechaFinCambio { get; set; }
}
