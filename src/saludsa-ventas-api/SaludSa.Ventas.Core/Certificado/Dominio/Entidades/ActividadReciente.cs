namespace SaludSa.Ventas.Core.Certificado.Dominio.Entidades;

/// <summary>
/// Entidad de dominio que representa una actividad reciente
/// </summary>
public sealed class ActividadReciente
{
    public Guid IdVenta { get; init; }
    public DateTime? FechaCreacion { get; init; }
    public string IdCatEstado { get; init; } = string.Empty;
    public string IdCatPeriodicidadPago { get; init; } = string.Empty;
    public int IdPlan { get; init; }
    public Guid IdCompania { get; init; }
}
