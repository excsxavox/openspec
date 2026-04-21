using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Modelos;

/// <summary>
/// Parametrización de puntos y catálogo de planes resuelto para el cómputo de incentivos por puntos.
/// Incluye mapas por <c>IdPlan</c> (presupuesto y filas <c>PUNTO</c> por plan), por <c>IdGrupoProducto</c> y por <c>IdProducto</c> cuando
/// <c>TipoParametro</c> es <c>NUMERO_PUNTOS_POR_GRUPO_PRODUCTO</c>, <c>NUMERO_PUNTOS_POR_PRODUCTO</c> o equivalentes de upgrade.
/// <see cref="XStageCodeMotor"/> alimenta el encabezado <c>x-stageCode</c> del motor de reglas (comisión vendedor).
/// </summary>
public sealed record IncentivosPuntosContextoParametros(
    Dictionary<int, decimal> PuntosPorPlan,
    Dictionary<int, decimal> PuntosUpgradePorPlan,
    Dictionary<int, decimal> PuntosVentaNuevaPorGrupoProducto,
    Dictionary<int, decimal> PuntosUpgradePorGrupoProducto,
    Dictionary<int, decimal> PuntosVentaNuevaPorProducto,
    Dictionary<int, decimal> PuntosUpgradePorProducto,
    decimal? MetaPuntosNivel1,
    IReadOnlyDictionary<int, PlanCompletoInfo>? PlanesCatalogo,
    List<ParametroIncentivoDto> ParametrosLista,
    string? XStageCodeMotor);
