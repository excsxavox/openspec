namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Vigencia de un lugar en zonificación asociada a una fila de incentivos por puntos.
/// </summary>
public class IncentivoPuntosLugarVigenciaDto
{
    /// <summary>Identificador del lugar.</summary>
    public Guid IdLugar { get; set; }

    /// <summary>Inicio del cambio de vigencia en zonificación.</summary>
    public DateTime? FechaInicioCambio { get; set; }

    /// <summary>Fin del cambio de vigencia en zonificación.</summary>
    public DateTime? FechaFinCambio { get; set; }
}
