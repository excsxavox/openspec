namespace SaludSa.IncentivoFunction.Domain.Entidades;

/// <summary>
/// Resultado del detalle de incentivos Internacional por (idVendedor o idGerente) y plan.
/// Una fila por plan con métricas de ventas cobradas y puntos para la pantalla y para sumar total a la regla.
/// </summary>
public class DetalleIncentivosInternacionalPorPlanInfo
{
    /// <summary>Identificador del vendedor o del gerente (cuando codigoPerfil = GERENTE).</summary>
    public Guid IdVendedor { get; init; }

    /// <summary>Identificador del plan (producto).</summary>
    public int IdPlan { get; init; }

    /// <summary>Ventas del mes actual cobradas (primera cuota en el período).</summary>
    public int VentasMesActualCobradas { get; init; }

    /// <summary>Ventas de meses anteriores cobradas en el período (primera cuota en el período).</summary>
    public int VentasMesesAnterioresCobradas { get; init; }

    /// <summary>Ventas cobradas y digitalizadas (con documento CodigoDigitalizacion).</summary>
    public int VentasCobradasDigitalizadas { get; init; }

    /// <summary>Puntos ganados por ventas (aplicando puntos por plan desde parametros).</summary>
    public int PuntosGanadosVentas { get; init; }

    /// <summary>Puntos ganados por upgrades (parametrizable; 0 si no aplica).</summary>
    public int PuntosGanadosUpgrades { get; init; }

    /// <summary>Puntos ganados del plan (ventas + upgrades).</summary>
    public int PuntosGanadosPlan { get; init; }

    /// <summary>Puntos por ventas cobradas y digitalizadas en este plan. Se suma en orquestador para TotalPuntosNexsa.</summary>
    public int TotalPuntosDigitalizadosPlan { get; init; }
}
