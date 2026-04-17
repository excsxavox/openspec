using System.Collections.Generic;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Agrega los rubros de <see cref="VentaRealizadaPuntosCalculadora"/> por par vendedor–lugar en el periodo (merge CUB por mes),
/// misma parametrización que <see cref="IncentivosPorAgenciaTablaPuntosCobradosPeriodoSincronizacionHelper"/>.
/// </summary>
public static class IncentivosPorAgenciaVentasRealizadasPuntosAgregacionHelper
{
    /// <summary>
    /// Suma por <c>(IdVendedor, IdLugar)</c> los cinco rubros de puntos de cada fila del merge CUB en todos los meses.
    /// </summary>
    /// <param name="agrupadasPorMes">Precarga CUB por mes.</param>
    /// <param name="parametrosIncentivoPorAgencia">Parámetros del incentivo <c>IncentivosPorAgencia</c>.</param>
    /// <param name="idsVentasConNumeroCertificadoEnDocumentos">Ventas con <c>NumeroCertificado</c> en documento activo.</param>
    /// <param name="planesPorIdPlan">Opcional; catálogo Affinity para <c>ProductoPuntos_*</c> en mapas por producto/grupo.</param>
    /// <returns>Filas agregadas sin datos de usuario ni nombre de lugar (se completan después).</returns>
    public static List<IncentivoVentaRealizadaEjecutivoDto> AgregarRubrosPuntosPorVendedorYLugar(
        IReadOnlyList<VentasPrimeraCuotaCubPorMesLectura>? agrupadasPorMes,
        IReadOnlyList<ParametroIncentivoDto>? parametrosIncentivoPorAgencia,
        IReadOnlySet<Guid>? idsVentasConNumeroCertificadoEnDocumentos,
        IReadOnlyDictionary<int, PlanCompletoInfo>? planesPorIdPlan = null)
    {
        if (agrupadasPorMes == null || agrupadasPorMes.Count == 0)
        {
            return new List<IncentivoVentaRealizadaEjecutivoDto>();
        }

        var parametros = parametrosIncentivoPorAgencia ?? Array.Empty<ParametroIncentivoDto>();
        var (mapaVentaNueva, mapaUpgrade, mapaGrupoNueva, mapaGrupoUpgrade, mapaProductoNueva, mapaProductoUpgrade) =
            IncentivoParametrosPlanDesdeListaHelper.ConstruirMapasPuntosPorPlanDesdeParametros(parametros, planesPorIdPlan);
        decimal? metaRespaldo = IncentivoParametrosPlanDesdeListaHelper.IntentarObtenerDecimalParametroPresupuesto(
                parametros,
                IncentivosPorAgenciaParametrizacionConstantes.ParametroMetaPuntosGerenteNivel1,
                out var metaLeida)
            ? metaLeida
            : null;

        var idsConNumeroCertificado = idsVentasConNumeroCertificadoEnDocumentos ?? new HashSet<Guid>();
        var acumulado = new Dictionary<(Guid IdVendedor, Guid IdLugar), (decimal Pv, decimal Pnc, decimal Pc, decimal Pcma, decimal Pnd)>();

        foreach (var grupoMes in agrupadasPorMes)
        {
            if (grupoMes.Filas == null || grupoMes.Filas.Count == 0)
            {
                continue;
            }

            var inicioPeriodo = new DateTime(
                grupoMes.PrimerDiaMesCalendario.Year,
                grupoMes.PrimerDiaMesCalendario.Month,
                1,
                0,
                0,
                0,
                DateTimeKind.Unspecified);
            var finExclusivoPeriodo = inicioPeriodo.AddMonths(1);
            var periodo = new PeriodoVentasRealizadas(inicioPeriodo, finExclusivoPeriodo);

            foreach (var filaJoin in grupoMes.Filas)
            {
                var venta = VentaPrimeraCuotaCubPorRangoMapeoHelper.CrearVentaParaCalculoPuntos(filaJoin, planesPorIdPlan);
                var cub = VentaPrimeraCuotaCubPorRangoMapeoHelper.CrearLecturaCubDesdeFilaJoin(filaJoin);
                var tieneNumeroCertificado = idsConNumeroCertificado.Contains(filaJoin.IdVentas);
                var detalle = VentaRealizadaPuntosCalculadora.Calcular(
                    venta,
                    new VentaRealizadaPuntosCalculoParametros(
                        periodo,
                        mapaVentaNueva,
                        mapaUpgrade,
                        metaRespaldo,
                        cub,
                        tieneNumeroCertificado,
                        mapaGrupoNueva,
                        mapaGrupoUpgrade,
                        mapaProductoNueva,
                        mapaProductoUpgrade));

                var clave = (filaJoin.IdVendedor, filaJoin.IdLugar);
                if (!acumulado.TryGetValue(clave, out var prev))
                {
                    prev = (0, 0, 0, 0, 0);
                }

                acumulado[clave] = (
                    prev.Pv + detalle.PuntosVendidos,
                    prev.Pnc + detalle.PuntosNoCobrados,
                    prev.Pc + detalle.PuntosCobrados,
                    prev.Pcma + detalle.PuntosCobradosMesesAnteriores,
                    prev.Pnd + detalle.PuntosNoDigitalizados);
            }
        }

        var lista = new List<IncentivoVentaRealizadaEjecutivoDto>(acumulado.Count);
        foreach (var kv in acumulado)
        {
            var (idVendedor, idLugar) = kv.Key;
            var t = kv.Value;
            lista.Add(new IncentivoVentaRealizadaEjecutivoDto
            {
                IdUsuarioVendedor = idVendedor,
                IdLugar = idLugar,
                IdVendedor = idVendedor.ToString(),
                PuntosVendidos = t.Pv,
                PuntosNoCobrados = t.Pnc,
                PuntosCobrados = t.Pc,
                PuntosCobradosMesesAnteriores = t.Pcma,
                PuntosNoDigitalizados = t.Pnd
            });
        }

        return lista
            .OrderBy(x => x.IdLugar)
            .ThenBy(x => x.IdUsuarioVendedor)
            .ToList();
    }
}
