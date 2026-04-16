using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Contexto precargado para armar el detalle de puntos de ventas realizadas sobre un lote de ventas (evita N+1):
/// parámetros por compañía, CUB por contrato Affinity e identificadores de ventas digitalizadas.
/// </summary>
/// <param name="FechaInicio">Inicio inclusivo del rango temporal usado en el cálculo.</param>
/// <param name="FechaFinExclusivo">Fin exclusivo del rango temporal.</param>
/// <param name="ParametrosPorCompania">Mapas de puntos por compañía del lote.</param>
/// <param name="CubPorContrato">Primera cuota CUB indexada por <c>IdContratoAffinity</c>.</param>
/// <param name="IdsVentasDigitalizadas">Ventas con código de digitalización en el lote.</param>
public sealed record DetallePuntosVentasRealizadasContext(
    DateTime FechaInicio,
    DateTime FechaFinExclusivo,
    Dictionary<Guid, ParametrosPuntosVentaRealizada> ParametrosPorCompania,
    IReadOnlyDictionary<long, PrimeraCuotaPorContratoAffinityLectura> CubPorContrato,
    HashSet<Guid> IdsVentasDigitalizadas);
