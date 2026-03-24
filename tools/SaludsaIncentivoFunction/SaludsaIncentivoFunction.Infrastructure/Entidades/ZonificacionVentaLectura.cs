namespace SaludSa.IncentivoFunction.Infrastructure.Entidades;

/// <summary>
/// Lectura de filas de Ventas.ZonificacionVenta para resolver perfil y lugar por fecha de venta.
/// </summary>
internal sealed class ZonificacionVentaLectura
{
    public Guid IdZonificacionVenta { get; set; }
    public Guid IdLugar { get; set; }
    public Guid IdUsuario { get; set; }
    public bool Activo { get; set; }
    public DateTime? FechaEliminacion { get; set; }
    public Guid IdCompania { get; set; }
    public Guid? IdPerfil { get; set; }
    public string? CodigoPerfil { get; set; }
    public DateTime? FechaInicioCambio { get; set; }
    public DateTime? FechaFinCambio { get; set; }
}
