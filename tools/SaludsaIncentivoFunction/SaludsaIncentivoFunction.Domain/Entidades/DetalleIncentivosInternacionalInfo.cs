namespace SaludSa.IncentivoFunction.Domain.Entidades;

/// <summary>
/// Resultado del detalle de incentivos Internacional: por vendedor, puntos ganados, puntos cobrados meses anteriores y total (solo ventas cobradas).
/// </summary>
public class DetalleIncentivosInternacionalInfo
{
    /// <summary>Identificador del vendedor (asesor).</summary>
    public Guid IdVendedor { get; init; }

    /// <summary>Puntos por ventas del período cobradas (FechaVenta en [fechaInicio, fechaFin) y existentes en primera cuota).</summary>
    public int PuntosGanados { get; init; }

    /// <summary>Puntos por ventas de meses anteriores cuya primera cuota se cobró en el período (CMP_FECHA_PAGADA en [fechaInicio, fechaFin)).</summary>
    public int PuntosCobradosMesesAnteriores { get; init; }

    /// <summary>Total de puntos en el período (PuntosGanados + PuntosCobradosMesesAnteriores). Solo ventas cobradas. Mapeable a TotalPuntosNexsa en la regla.</summary>
    public int TotalPuntos { get; init; }

    /// <summary>Total de puntos por ventas cobradas y digitalizadas (al menos un documento con CodigoDigitalizacion no null ni vacío). Para cumplimiento/regla.</summary>
    public int TotalPuntosDigitalizados { get; init; }

    /// <summary>Identificadores de lugares concatenados (para enriquecimiento en orquestador).</summary>
    public string? IdLugaresConcatenados { get; init; }
}
