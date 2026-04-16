using System;
using System.Collections.Generic;
using System.Linq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Rellena por mes <see cref="FilaTablaIncentivosPorAgenciaDto.PuntosCobradosPeriodo"/>,
/// <see cref="FilaTablaIncentivosPorAgenciaDto.PuntosDigitalizadosPeriodo"/> y
/// <see cref="FilaTablaIncentivosPorAgenciaDto.PuntosNoDigitalizadosPeriodo"/> a partir del merge ventas + CUB (precarga),
/// con <see cref="VentaRealizadaPuntosCalculadora"/>.
/// <see cref="FilaTablaIncentivosPorAgenciaDto.PuntosCobradosPeriodo"/> y <see cref="FilaTablaIncentivosPorAgenciaDto.PuntosDigitalizadosPeriodo"/> suman
/// <strong>una vez por venta</strong> (<c>IdVentas</c>) sobre las filas del merge CUB del mes en <paramref name="agrupadasPorMes"/> (el universo puede venir
/// ya filtrado por zona y, si aplica en el caso de uso, por criterios <c>AGRUPACION</c> producto/grupo con OR). Digitalizados suman el mismo rubro cobrado
/// solo en ventas con documento y <c>NumeroCertificado</c> en <paramref name="idsVentasConNumeroCertificadoEnDocumentos"/>.
/// </summary>
public static class IncentivosPorAgenciaTablaPuntosCobradosPeriodoSincronizacionHelper
{
    /// <summary>
    /// Por cada mes: suma <c>PuntosCobrados</c> + <c>PuntosCobradosMesesAnteriores</c> recorriendo cada fila del merge CUB
    /// (<strong>una vez por <c>IdVentas</c></strong>; columna cobrados).
    /// Para <see cref="FilaTablaIncentivosPorAgenciaDto.PuntosDigitalizadosPeriodo"/>, aplica la misma suma de cobrados solo a ventas
    /// cuyo <c>IdVentas</c> está en <paramref name="idsVentasConNumeroCertificadoEnDocumentos"/> (join documentación tras CUB).
    /// Para <see cref="FilaTablaIncentivosPorAgenciaDto.PuntosNoDigitalizadosPeriodo"/>, suma el rubro <c>PuntosNoDigitalizados</c> del calculador en todas las filas del mes.
    /// Recalcula cumplimiento y <c>TOTALES</c>.
    /// </summary>
    /// <param name="filas">Filas de la tabla (mensuales y eventual total previo).</param>
    /// <param name="agrupadasPorMes">Precarga CUB por mes (tras filtro de zona).</param>
    /// <param name="parametrosIncentivoPorAgencia">Parámetros vigentes del incentivo <c>IncentivosPorAgencia</c>.</param>
    /// <param name="idsVentasConNumeroCertificadoEnDocumentos">
    /// <c>IdVentas</c> del universo CUB con documento activo y <c>NumeroCertificado</c> no nulo ni blanco.
    /// </param>
    /// <param name="planesPorIdPlan">Opcional; catálogo Affinity para aplicar <c>ProductoPuntos_*</c> a mapas por producto/grupo.</param>
    public static void SincronizarPuntosCobradosPeriodoDesdeVentasCubPorMes(
        List<FilaTablaIncentivosPorAgenciaDto> filas,
        IReadOnlyList<VentasPrimeraCuotaCubPorMesLectura>? agrupadasPorMes,
        IReadOnlyList<ParametroIncentivoDto>? parametrosIncentivoPorAgencia,
        IReadOnlySet<Guid>? idsVentasConNumeroCertificadoEnDocumentos,
        IReadOnlyDictionary<int, PlanCompletoInfo>? planesPorIdPlan = null)
    {
        ArgumentNullException.ThrowIfNull(filas);
        if (agrupadasPorMes == null || agrupadasPorMes.Count == 0)
        {
            return;
        }

        var parametros = parametrosIncentivoPorAgencia ?? Array.Empty<ParametroIncentivoDto>();
        var mapasYMeta = ConstruirMapasYMetaRespaldoPuntosDesdeParametros(parametros, planesPorIdPlan);
        var idsConNumeroCertificado = idsVentasConNumeroCertificadoEnDocumentos ?? new HashSet<Guid>();
        var sumasPorMes = AcumularSumasPuntosCobradosDigitalizadosYNoDigitalizadosPorMes(
            agrupadasPorMes,
            idsConNumeroCertificado,
            mapasYMeta,
            planesPorIdPlan);

        AplicarSumasMensualesAFilasTablaYRecalcularCumplimiento(filas, sumasPorMes);
        IncentivosPorAgenciaTablaTotalesHelper.AgregarOReemplazarFilaTotales(filas);
    }

    /// <summary>
    /// Mapas de puntos por plan/grupo y meta de respaldo desde parámetros del incentivo.
    /// </summary>
    private readonly record struct MapasYMetaPuntosCobradosPeriodo(
        Dictionary<int, decimal> MapaVentaNueva,
        Dictionary<int, decimal> MapaUpgrade,
        Dictionary<int, decimal> MapaGrupoNueva,
        Dictionary<int, decimal> MapaGrupoUpgrade,
        Dictionary<int, decimal> MapaProductoNueva,
        Dictionary<int, decimal> MapaProductoUpgrade,
        decimal? MetaRespaldo);

    /// <summary>
    /// Totales por año-mes para las tres columnas de puntos del periodo.
    /// </summary>
    private readonly record struct SumasPuntosCobradosPorAnioMes(
        Dictionary<(int Anio, int Mes), decimal> Cobrados,
        Dictionary<(int Anio, int Mes), decimal> DigitalizadosCobrados,
        Dictionary<(int Anio, int Mes), decimal> NoDigitalizados);

    /// <summary>
    /// Construye mapas de puntos y meta nivel 1 desde la lista de parámetros.
    /// </summary>
    private static MapasYMetaPuntosCobradosPeriodo ConstruirMapasYMetaRespaldoPuntosDesdeParametros(
        IReadOnlyList<ParametroIncentivoDto> parametros,
        IReadOnlyDictionary<int, PlanCompletoInfo>? planesPorIdPlan)
    {
        var (mapaVentaNueva, mapaUpgrade, mapaGrupoNueva, mapaGrupoUpgrade, mapaProductoNueva, mapaProductoUpgrade) =
            IncentivoParametrosPlanDesdeListaHelper.ConstruirMapasPuntosPorPlanDesdeParametros(parametros, planesPorIdPlan);
        decimal? metaRespaldo = IncentivoParametrosPlanDesdeListaHelper.IntentarObtenerDecimalParametroPresupuesto(
                parametros,
                IncentivosPorAgenciaParametrizacionConstantes.ParametroMetaPuntosGerenteNivel1,
                out var metaLeida)
            ? metaLeida
            : null;

        return new MapasYMetaPuntosCobradosPeriodo(
            mapaVentaNueva,
            mapaUpgrade,
            mapaGrupoNueva,
            mapaGrupoUpgrade,
            mapaProductoNueva,
            mapaProductoUpgrade,
            metaRespaldo);
    }

    /// <summary>
    /// Recorre la precarga CUB por mes y acumula sumas de cobrados, digitalizados y no digitalizados.
    /// </summary>
    private static SumasPuntosCobradosPorAnioMes AcumularSumasPuntosCobradosDigitalizadosYNoDigitalizadosPorMes(
        IReadOnlyList<VentasPrimeraCuotaCubPorMesLectura> agrupadasPorMes,
        IReadOnlySet<Guid> idsConNumeroCertificado,
        MapasYMetaPuntosCobradosPeriodo mapasYMeta,
        IReadOnlyDictionary<int, PlanCompletoInfo>? planesPorIdPlan)
    {
        var sumaCobrados = new Dictionary<(int Anio, int Mes), decimal>();
        var sumaDigitalizados = new Dictionary<(int Anio, int Mes), decimal>();
        var sumaNoDigitalizados = new Dictionary<(int Anio, int Mes), decimal>();

        foreach (var grupoMes in agrupadasPorMes)
        {
            AcumularSumasDeUnGrupoMesSiTieneFilas(
                grupoMes,
                idsConNumeroCertificado,
                mapasYMeta,
                planesPorIdPlan,
                sumaCobrados,
                sumaDigitalizados,
                sumaNoDigitalizados);
        }

        return new SumasPuntosCobradosPorAnioMes(sumaCobrados, sumaDigitalizados, sumaNoDigitalizados);
    }

    /// <summary>
    /// Suma los rubros del calculador para todas las filas de un mes y guarda en los diccionarios por clave año-mes.
    /// </summary>
    private static void AcumularSumasDeUnGrupoMesSiTieneFilas(
        VentasPrimeraCuotaCubPorMesLectura grupoMes,
        IReadOnlySet<Guid> idsConNumeroCertificado,
        MapasYMetaPuntosCobradosPeriodo mapasYMeta,
        IReadOnlyDictionary<int, PlanCompletoInfo>? planesPorIdPlan,
        Dictionary<(int Anio, int Mes), decimal> sumaCobrados,
        Dictionary<(int Anio, int Mes), decimal> sumaDigitalizados,
        Dictionary<(int Anio, int Mes), decimal> sumaNoDigitalizados)
    {
        if (grupoMes.Filas == null || grupoMes.Filas.Count == 0)
        {
            return;
        }

        var periodo = CrearPeriodoVentasRealizadasDesdePrimerDiaMes(grupoMes.PrimerDiaMesCalendario);
        var (sumaMes, sumaDigitalizadosMes, sumaNoDigitalizadosMes) = SumarRubrosPuntosParaFilasDelMes(
            grupoMes.Filas,
            periodo,
            idsConNumeroCertificado,
            mapasYMeta,
            planesPorIdPlan);

        var clave = (grupoMes.PrimerDiaMesCalendario.Year, grupoMes.PrimerDiaMesCalendario.Month);
        sumaCobrados[clave] = sumaMes;
        sumaDigitalizados[clave] = sumaDigitalizadosMes;
        sumaNoDigitalizados[clave] = sumaNoDigitalizadosMes;
    }

    /// <summary>
    /// Construye el intervalo half-open del mes calendario de referencia.
    /// </summary>
    private static PeriodoVentasRealizadas CrearPeriodoVentasRealizadasDesdePrimerDiaMes(DateTime primerDiaMesCalendario)
    {
        var inicioPeriodo = new DateTime(
            primerDiaMesCalendario.Year,
            primerDiaMesCalendario.Month,
            1,
            0,
            0,
            0,
            DateTimeKind.Unspecified);
        var finExclusivoPeriodo = inicioPeriodo.AddMonths(1);
        return new PeriodoVentasRealizadas(inicioPeriodo, finExclusivoPeriodo);
    }

    /// <summary>
    /// Calcula sumas de cobrados, subconjunto digitalizado y no digitalizados para las filas merge del mes.
    /// </summary>
    private static (decimal SumaCobrados, decimal SumaDigitalizadosCobrados, decimal SumaNoDigitalizados) SumarRubrosPuntosParaFilasDelMes(
        List<VentaConPrimeraCuotaCubPorRangoLectura> filasJoin,
        PeriodoVentasRealizadas periodo,
        IReadOnlySet<Guid> idsConNumeroCertificado,
        MapasYMetaPuntosCobradosPeriodo mapasYMeta,
        IReadOnlyDictionary<int, PlanCompletoInfo>? planesPorIdPlan)
    {
        decimal sumaMes = 0;
        decimal sumaDigitalizadosMes = 0;
        decimal sumaNoDigitalizadosMes = 0;

        foreach (var filaJoin in filasJoin)
        {
            var detalle = CalcularDetallePuntosVentaRealizadaParaFilaJoin(
                filaJoin,
                periodo,
                idsConNumeroCertificado,
                mapasYMeta,
                planesPorIdPlan);
            var cobradosEnPeriodo = detalle.PuntosCobrados + detalle.PuntosCobradosMesesAnteriores;
            sumaMes += cobradosEnPeriodo;
            sumaNoDigitalizadosMes += detalle.PuntosNoDigitalizados;

            if (idsConNumeroCertificado.Contains(filaJoin.IdVentas))
            {
                sumaDigitalizadosMes += cobradosEnPeriodo;
            }
        }

        return (sumaMes, sumaDigitalizadosMes, sumaNoDigitalizadosMes);
    }

    /// <summary>
    /// Ejecuta <see cref="VentaRealizadaPuntosCalculadora.Calcular"/> para una fila del merge CUB.
    /// </summary>
    private static VentaRealizadaPuntosDto CalcularDetallePuntosVentaRealizadaParaFilaJoin(
        VentaConPrimeraCuotaCubPorRangoLectura filaJoin,
        PeriodoVentasRealizadas periodo,
        IReadOnlySet<Guid> idsConNumeroCertificado,
        MapasYMetaPuntosCobradosPeriodo mapasYMeta,
        IReadOnlyDictionary<int, PlanCompletoInfo>? planesPorIdPlan)
    {
        var venta = VentaPrimeraCuotaCubPorRangoMapeoHelper.CrearVentaParaCalculoPuntos(filaJoin, planesPorIdPlan);
        var cub = VentaPrimeraCuotaCubPorRangoMapeoHelper.CrearLecturaCubDesdeFilaJoin(filaJoin);
        var tieneNumeroCertificado = idsConNumeroCertificado.Contains(filaJoin.IdVentas);
        var detalle = VentaRealizadaPuntosCalculadora.Calcular(
            venta,
            new VentaRealizadaPuntosCalculoParametros(
                periodo,
                mapasYMeta.MapaVentaNueva,
                mapasYMeta.MapaUpgrade,
                mapasYMeta.MetaRespaldo,
                cub,
                tieneNumeroCertificado,
                mapasYMeta.MapaGrupoNueva,
                mapasYMeta.MapaGrupoUpgrade,
                mapasYMeta.MapaProductoNueva,
                mapasYMeta.MapaProductoUpgrade));
        return detalle;
    }

    /// <summary>
    /// Asigna las sumas por mes a cada fila de la tabla (no TOTALES) y recalcula cumplimiento.
    /// </summary>
    private static void AplicarSumasMensualesAFilasTablaYRecalcularCumplimiento(
        List<FilaTablaIncentivosPorAgenciaDto> filas,
        SumasPuntosCobradosPorAnioMes sumasPorMes)
    {
        foreach (var fila in filas.Where(f => !f.EsFilaTotales))
        {
            if (fila.ReferenciaPrimerDiaMesCalendario is not { } refMes)
            {
                continue;
            }

            var claveFila = (refMes.Year, refMes.Month);
            AsignarTresRubrosPeriodoSiExistenEnSumas(fila, claveFila, sumasPorMes);
            fila.Cumplimiento = CumplimientoIncentivosPorAgenciaFormateador.FormatearReglaDeTresParaFila(fila);
        }
    }

    /// <summary>
    /// Copia totales de diccionarios a la fila cuando hay entrada para el año-mes.
    /// </summary>
    private static void AsignarTresRubrosPeriodoSiExistenEnSumas(
        FilaTablaIncentivosPorAgenciaDto fila,
        (int Year, int Month) claveFila,
        SumasPuntosCobradosPorAnioMes sumasPorMes)
    {
        if (sumasPorMes.Cobrados.TryGetValue(claveFila, out var puntos))
        {
            fila.PuntosCobradosPeriodo = puntos;
        }

        if (sumasPorMes.DigitalizadosCobrados.TryGetValue(claveFila, out var puntosDigitalizados))
        {
            fila.PuntosDigitalizadosPeriodo = puntosDigitalizados;
        }

        if (sumasPorMes.NoDigitalizados.TryGetValue(claveFila, out var puntosNoDigitalizados))
        {
            fila.PuntosNoDigitalizadosPeriodo = puntosNoDigitalizados;
        }
    }
}
