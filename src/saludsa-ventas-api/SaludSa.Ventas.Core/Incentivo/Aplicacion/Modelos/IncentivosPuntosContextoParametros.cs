using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Modelos;

/// <summary>
/// Parametrización de puntos y catálogo de planes resuelto para el cómputo de incentivos por puntos.
/// <see cref="XStageCodeMotor"/> alimenta el encabezado <c>x-stageCode</c> del motor de reglas (comisión vendedor).
/// </summary>
public sealed record IncentivosPuntosContextoParametros(
    Dictionary<int, decimal> PuntosPorPlan,
    Dictionary<int, decimal> PuntosUpgradePorPlan,
    decimal? MetaPuntosNivel1,
    IReadOnlyDictionary<int, PlanCompletoInfo>? PlanesCatalogo,
    List<ParametroIncentivoDto> ParametrosLista,
    string? XStageCodeMotor);
