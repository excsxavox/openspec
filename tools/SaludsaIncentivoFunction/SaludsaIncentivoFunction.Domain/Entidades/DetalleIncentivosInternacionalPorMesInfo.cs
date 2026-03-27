namespace SaludSa.IncentivoFunction.Domain.Entidades;

/// <summary>
/// Detalle de incentivos Internacional agrupado por mes calendario: misma lógica de puntos que
/// <see cref="DetalleIncentivosInternacionalInfo"/> (primera cuota, digitalización, upgrade), con
/// imputación al mes de <c>FechaVenta</c> para ventas del período y al mes de <c>CmpFechaPagada</c>
/// para cobros de ventas anteriores dentro del período del informe.
/// </summary>
public class DetalleIncentivosInternacionalPorMesInfo
{
    /// <summary>Año calendario del bucket (p. ej. 2025).</summary>
    public int Anio { get; init; }

    /// <summary>Mes calendario del bucket (1–12).</summary>
    public int Mes { get; init; }

    /// <summary>Vendedor o gerente (informe GERENTE), igual que <see cref="DetalleIncentivosInternacionalInfo.IdVendedor"/>.</summary>
    public Guid IdVendedor { get; init; }

    /// <summary>Puntos por ventas con <c>FechaVenta</c> en este mes y dentro del período del informe.</summary>
    public int PuntosGanados { get; init; }

    /// <summary>Puntos por ventas anteriores al período cuya primera cuota se cobró en este mes calendario dentro del período.</summary>
    public int PuntosCobradosMesesAnteriores { get; init; }

    /// <summary>Suma de puntos del mes (<see cref="PuntosGanados"/> + <see cref="PuntosCobradosMesesAnteriores"/>).</summary>
    public int TotalPuntos { get; init; }

    /// <summary>Puntos digitalizados del mes (misma definición que el detalle agregado).</summary>
    public int TotalPuntosDigitalizados { get; init; }

    /// <summary>Identificadores de lugar concatenados por coma para enriquecimiento en API Ventas.</summary>
    public string? IdLugaresConcatenados { get; init; }

    /// <summary>
    /// Lugares con fechas de vigencia en <c>ZonificacionVenta</c> (mismo contrato que <see cref="DetalleIncentivosInternacionalInfo"/>).
    /// </summary>
    public IReadOnlyList<LugarVigenciaZonificacionInternacional> LugaresConVigenciaZonificacion { get; init; } =
        Array.Empty<LugarVigenciaZonificacionInternacional>();

    /// <summary>Identificador de perfil en <c>ZonificacionVenta</c> para el usuario de la fila en el período del informe.</summary>
    public Guid? IdPerfil { get; init; }

    /// <summary>Denominador del promedio cuando el informe es por gerente; en otro caso <c>null</c>.</summary>
    public int? NumeroVendedores { get; init; }
}
