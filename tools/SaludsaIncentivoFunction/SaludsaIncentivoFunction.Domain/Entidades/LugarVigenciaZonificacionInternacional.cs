namespace SaludSa.IncentivoFunction.Domain.Entidades;

/// <summary>
/// Vigencia de <c>ZonificacionVenta</c> para un lugar en el detalle Internacional (alineado al orden de <see cref="DetalleIncentivosInternacionalInfo.IdLugaresConcatenados"/>).
/// </summary>
public sealed class LugarVigenciaZonificacionInternacional
{
    /// <summary>Identificador del lugar.</summary>
    public Guid IdLugar { get; init; }

    /// <summary>Inicio de vigencia de la fila de zonificación (inclusive).</summary>
    public DateTime? FechaInicioCambio { get; init; }

    /// <summary>Fin de vigencia de la fila (exclusive si tiene valor; null = sin fin acotado).</summary>
    public DateTime? FechaFinCambio { get; init; }
}
