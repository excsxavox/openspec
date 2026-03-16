namespace SaludSa.IncentivoFunction.Domain.Entidades;

/// <summary>
/// Resultado del detalle de incentivos Internacional: por vendedor, total de puntos en el período (sin agrupación por mes).
/// </summary>
public class DetalleIncentivosInternacionalInfo
{
    /// <summary>Identificador del vendedor (asesor).</summary>
    public Guid IdVendedor { get; init; }

    /// <summary>Total de puntos en el período (suma de puntos por plan, sin desglose por mes).</summary>
    public int TotalPuntos { get; init; }

    /// <summary>Identificadores de lugares concatenados (para enriquecimiento en orquestador).</summary>
    public string? IdLugaresConcatenados { get; init; }
}
