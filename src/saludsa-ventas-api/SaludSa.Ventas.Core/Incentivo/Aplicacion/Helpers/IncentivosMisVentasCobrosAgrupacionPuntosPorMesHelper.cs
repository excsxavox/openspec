using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Genera líneas de métricas «cobros por agrupación» alineadas a la tabla internacional: puntos cobrados en el mes de la venta
/// vs puntos por cobros de ventas de meses anteriores, por cada fila <c>AGRUPACION</c> de parametrización.
/// </summary>
public static class IncentivosMisVentasCobrosAgrupacionPuntosPorMesHelper
{
    private const string NombreAgrupacionFamiliaProtegidaPlus = "Familia Protegida Plus";
    private const string EtiquetaUiCobrosFamiliaProtegidaPlus = "Cobros FPP";
    private const string EtiquetaUiCobrosFamiliaProtegida = "Cobros FP";
    private const string NombreAgrupacionEmpresaProtegida = "EMPRESA PROTEGIDA";
    private const string EtiquetaUiCobrosEmpresaProtegida = "Cobros EP";
    private const string NombreAgrupacionHogarProtegido = "HOGAR PROTEGIDO";
    private const string EtiquetaUiCobrosHogarProtegido = "Cobros HP";

    /// <summary>
    /// Construye líneas para UI: primero todas las de «mes actual», luego todas las de «meses anteriores».
    /// </summary>
    /// <param name="agrupadasPorMes">Precarga CUB por mes (dominio).</param>
    /// <param name="filasMensualesTabla">Filas mensuales de la tabla de incentivos (orden cronológico, sin TOTALES).</param>
    /// <param name="parametrosIncentivo">Parámetros del incentivo por agencia incluyendo filas <c>AGRUPACION</c> y <c>PUNTO</c>.</param>
    /// <returns>Listas vacías si no hay agrupaciones válidas o sin precarga.</returns>
    public static (List<IncentivosMisVentasCobrosAgrupacionLineaCalculoDto> LineasMesActual, List<IncentivosMisVentasCobrosAgrupacionLineaCalculoDto> LineasMesesAnteriores)
        ConstruirLineasCobrosPorAgrupacionMesActualYMesesAnteriores(
            IReadOnlyList<VentasPrimeraCuotaCubPorMesLectura>? agrupadasPorMes,
            IReadOnlyList<FilaTablaIncentivosPorAgenciaDto> filasMensualesTabla,
            IReadOnlyList<ParametroIncentivoDto> parametrosIncentivo)
    {
        var vacioMesActual = new List<IncentivosMisVentasCobrosAgrupacionLineaCalculoDto>();
        var vacioMesAnt = new List<IncentivosMisVentasCobrosAgrupacionLineaCalculoDto>();
        if (FaltanDatosParaConstruirLineasCobrosAgrupacion(agrupadasPorMes, filasMensualesTabla, parametrosIncentivo))
        {
            return (vacioMesActual, vacioMesAnt);
        }

        var agrupaciones = ObtenerAgrupacionesParametroOrdenadas(parametrosIncentivo);
        if (agrupaciones.Count == 0)
        {
            return (vacioMesActual, vacioMesAnt);
        }

        var mapasYMeta = ConstruirMapasYMeta(parametrosIncentivo);
        var mesPorClave = agrupadasPorMes!.ToDictionary(
            m => ClaveAnioMes(m.PrimerDiaMesCalendario),
            m => m,
            EqualityComparer<(int, int)>.Default);

        var lineasActual = new List<IncentivosMisVentasCobrosAgrupacionLineaCalculoDto>(agrupaciones.Count);
        var lineasAnt = new List<IncentivosMisVentasCobrosAgrupacionLineaCalculoDto>(agrupaciones.Count);

        foreach (var p in agrupaciones)
        {
            if (!IncentivosPorAgenciaAgrupacionProductoVentasFiltroHelper.IntentarCrearCriterioCubDesdeParametroAgrupacion(
                    p,
                    out var criterio))
            {
                continue;
            }

            var acumuladores = new AcumuladoresValoresPorMesCobrosAgrupacion();

            AcumularValoresPorFilasMensualesParaCriterio(
                filasMensualesTabla,
                mesPorClave,
                criterio,
                mapasYMeta,
                acumuladores);

            AgregarLineasCalculadasParaParametroAgrupacion(
                p,
                acumuladores.ValoresActual,
                acumuladores.ValoresAnt,
                acumuladores.CantidadesActual,
                acumuladores.CantidadesAnt,
                lineasActual,
                lineasAnt);
        }

        return (lineasActual, lineasAnt);
    }

    private static bool FaltanDatosParaConstruirLineasCobrosAgrupacion(
        IReadOnlyList<VentasPrimeraCuotaCubPorMesLectura>? agrupadasPorMes,
        IReadOnlyList<FilaTablaIncentivosPorAgenciaDto>? filasMensualesTabla,
        IReadOnlyList<ParametroIncentivoDto>? parametrosIncentivo) =>
        agrupadasPorMes == null
        || agrupadasPorMes.Count == 0
        || filasMensualesTabla == null
        || filasMensualesTabla.Count == 0
        || parametrosIncentivo == null
        || parametrosIncentivo.Count == 0;

    private static List<ParametroIncentivoDto> ObtenerAgrupacionesParametroOrdenadas(
        IReadOnlyList<ParametroIncentivoDto> parametrosIncentivo) =>
        parametrosIncentivo
            .Where(p =>
                string.Equals(
                    p.Tipo,
                    IncentivosPorAgenciaParametrizacionConstantes.TipoParametroIncentivoAgrupacion,
                    StringComparison.OrdinalIgnoreCase))
            .Where(p =>
                string.Equals(
                    p.TipoParametro,
                    IncentivosPorAgenciaParametrizacionConstantes.TipoParametroAgrupacionPorGrupoProducto,
                    StringComparison.OrdinalIgnoreCase)
                || string.Equals(
                    p.TipoParametro,
                    IncentivosPorAgenciaParametrizacionConstantes.TipoParametroAgrupacionPorProducto,
                    StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => EtiquetaAgrupacionParaOrden(p), StringComparer.OrdinalIgnoreCase)
            .ToList();

    private static void AcumularValoresPorFilasMensualesParaCriterio(
        IReadOnlyList<FilaTablaIncentivosPorAgenciaDto> filasMensualesTabla,
        Dictionary<(int, int), VentasPrimeraCuotaCubPorMesLectura> mesPorClave,
        IncentivosPorAgenciaAgrupacionCriterioCub criterio,
        MapasYMetaPuntos mapasYMeta,
        AcumuladoresValoresPorMesCobrosAgrupacion acumuladores)
    {
        foreach (var filaTabla in filasMensualesTabla)
        {
            if (filaTabla.EsFilaTotales || filaTabla.ReferenciaPrimerDiaMesCalendario is not { } refMes)
            {
                continue;
            }

            var clave = (refMes.Year, refMes.Month);
            if (!mesPorClave.TryGetValue(clave, out var grupoMes) || grupoMes.Filas.Count == 0)
            {
                acumuladores.ValoresActual.Add(0m);
                acumuladores.ValoresAnt.Add(0m);
                acumuladores.CantidadesActual.Add(0);
                acumuladores.CantidadesAnt.Add(0);
                continue;
            }

            var periodo = CrearPeriodoVentasRealizadasDesdePrimerDiaMes(grupoMes.PrimerDiaMesCalendario);
            var (sumPc, sumPcma, cntPc, cntPcma, _) = SumarPuntosYContarVentasDetallePorCriterio(
                grupoMes.Filas,
                periodo,
                criterio,
                mapasYMeta,
                null,
                null);

            acumuladores.ValoresActual.Add(sumPc);
            acumuladores.ValoresAnt.Add(sumPcma);
            acumuladores.CantidadesActual.Add(cntPc);
            acumuladores.CantidadesAnt.Add(cntPcma);
        }
    }

    /// <summary>
    /// Listas mutables de puntos y conteos por mes (mes actual vs meses anteriores) para una agrupación.
    /// </summary>
    private sealed class AcumuladoresValoresPorMesCobrosAgrupacion
    {
        internal List<decimal> ValoresActual { get; } = new();
        internal List<decimal> ValoresAnt { get; } = new();
        internal List<int> CantidadesActual { get; } = new();
        internal List<int> CantidadesAnt { get; } = new();
    }

    private static void AgregarLineasCalculadasParaParametroAgrupacion(
        ParametroIncentivoDto p,
        List<decimal> valoresActual,
        List<decimal> valoresAnt,
        List<int> cantidadesActual,
        List<int> cantidadesAnt,
        List<IncentivosMisVentasCobrosAgrupacionLineaCalculoDto> lineasActual,
        List<IncentivosMisVentasCobrosAgrupacionLineaCalculoDto> lineasAnt)
    {
        var nombre = EtiquetaConceptoAgrupacion(p);
        var etiquetaUi = EtiquetaConceptoCobrosAgrupacionParaUi(nombre);
        var idN = p.Id.ToString("N", CultureInfo.InvariantCulture);
        lineasActual.Add(new IncentivosMisVentasCobrosAgrupacionLineaCalculoDto
        {
            Codigo =
                $"{IncentivosMisVentasCobrosAgrupacionCodigosConstantes.PrefijoCodigoLineaCobrosAgrupacion}{idN}{IncentivosMisVentasCobrosAgrupacionCodigosConstantes.SufijoCodigoLineaMesActual}",
            ConceptoCalculo = $"{etiquetaUi} agencia",
            ValoresPorMes = valoresActual,
            CantidadRegistrosDetallePorMes = cantidadesActual
        });

        lineasAnt.Add(new IncentivosMisVentasCobrosAgrupacionLineaCalculoDto
        {
            Codigo =
                $"{IncentivosMisVentasCobrosAgrupacionCodigosConstantes.PrefijoCodigoLineaCobrosAgrupacion}{idN}{IncentivosMisVentasCobrosAgrupacionCodigosConstantes.SufijoCodigoLineaMesesAnteriores}",
            ConceptoCalculo = $"{etiquetaUi} meses anteriores agencia",
            ValoresPorMes = valoresAnt,
            CantidadRegistrosDetallePorMes = cantidadesAnt
        });
    }

    /// <summary>
    /// Obtiene los <c>IdVentas</c> del detalle de una celda mes × línea de cobros por agrupación, en el mismo orden y criterio que
    /// <see cref="SumarPuntosYContarVentasDetallePorCriterio"/> (puntos del mes de la venta vs meses anteriores).
    /// </summary>
    /// <param name="agrupadasPorMes">Precarga CUB por mes (dominio).</param>
    /// <param name="anio">Año calendario del mes de columna.</param>
    /// <param name="mes">Mes calendario 1–12.</param>
    /// <param name="parametroAgrupacion">Fila <c>AGRUPACION</c> de parametrización correspondiente al <c>codigoLinea</c>.</param>
    /// <param name="parametrosIncentivo">Lista completa de parámetros del incentivo (mapas de puntos y meta).</param>
    /// <param name="detalleEsMesActual"><c>true</c>: ventas con <c>PuntosCobrados</c> ≠ 0; <c>false</c>: con <c>PuntosCobradosMesesAnteriores</c> ≠ 0.</param>
    /// <returns>Lista vacía si no hay mes, criterio inválido o sin filas.</returns>
    public static List<Guid> ObtenerIdsVentasDetalleCobrosAgrupacionPorMes(
        IReadOnlyList<VentasPrimeraCuotaCubPorMesLectura>? agrupadasPorMes,
        int anio,
        int mes,
        ParametroIncentivoDto parametroAgrupacion,
        IReadOnlyList<ParametroIncentivoDto> parametrosIncentivo,
        bool detalleEsMesActual)
    {
        var vacio = new List<Guid>();
        if (agrupadasPorMes == null
            || agrupadasPorMes.Count == 0
            || parametrosIncentivo == null
            || parametrosIncentivo.Count == 0)
        {
            return vacio;
        }

        if (!IncentivosPorAgenciaAgrupacionProductoVentasFiltroHelper.IntentarCrearCriterioCubDesdeParametroAgrupacion(
                parametroAgrupacion,
                out var criterio))
        {
            return vacio;
        }

        var mesPorClave = agrupadasPorMes.ToDictionary(
            m => ClaveAnioMes(m.PrimerDiaMesCalendario),
            m => m,
            EqualityComparer<(int, int)>.Default);

        if (!mesPorClave.TryGetValue((anio, mes), out var grupoMes) || grupoMes.Filas.Count == 0)
        {
            return vacio;
        }

        var mapasYMeta = ConstruirMapasYMeta(parametrosIncentivo);
        var periodo = CrearPeriodoVentasRealizadasDesdePrimerDiaMes(grupoMes.PrimerDiaMesCalendario);
        var salida = new List<Guid>();
        foreach (var filaJoin in grupoMes.Filas)
        {
            if (!IncentivosPorAgenciaAgrupacionProductoVentasFiltroHelper.FilaCumpleCriterioAgrupacionCub(
                    filaJoin,
                    criterio))
            {
                continue;
            }

            var dto = CalcularPuntosVentaRealizada(filaJoin, periodo, mapasYMeta, null);
            if (detalleEsMesActual)
            {
                if (dto.PuntosCobrados != 0m)
                {
                    salida.Add(filaJoin.IdVentas);
                }
            }
            else if (dto.PuntosCobradosMesesAnteriores != 0m)
            {
                salida.Add(filaJoin.IdVentas);
            }
        }

        return salida;
    }

    private static string EtiquetaAgrupacionParaOrden(ParametroIncentivoDto p)
    {
        if (!string.IsNullOrWhiteSpace(p.Valor))
        {
            return p.Valor.Trim();
        }

        return (p.Descripcion ?? string.Empty).Trim();
    }

    private static string EtiquetaConceptoAgrupacion(ParametroIncentivoDto p)
    {
        var t = EtiquetaAgrupacionParaOrden(p);
        return string.IsNullOrEmpty(t) ? "Agrupación" : t;
    }

    /// <summary>
    /// Ajusta el texto mostrado en <c>conceptoCalculo</c> de las líneas de cobros por agrupación (p. ej. FP / FPP / EP / HP; sufijos <c> agencia</c> y <c> meses anteriores agencia</c>).
    /// </summary>
    private static string EtiquetaConceptoCobrosAgrupacionParaUi(string nombreEtiquetaParametro)
    {
        var normalizado = nombreEtiquetaParametro.Trim();
        if (string.Equals(normalizado, NombreAgrupacionFamiliaProtegidaPlus, StringComparison.OrdinalIgnoreCase))
        {
            return EtiquetaUiCobrosFamiliaProtegidaPlus;
        }

        if (string.Equals(
                normalizado,
                GrupoProductoCatalogoConstantes.TextoParcialNombreGrupoFamiliaProtegida,
                StringComparison.OrdinalIgnoreCase))
        {
            return EtiquetaUiCobrosFamiliaProtegida;
        }

        if (string.Equals(normalizado, NombreAgrupacionEmpresaProtegida, StringComparison.OrdinalIgnoreCase))
        {
            return EtiquetaUiCobrosEmpresaProtegida;
        }

        if (string.Equals(normalizado, NombreAgrupacionHogarProtegido, StringComparison.OrdinalIgnoreCase))
        {
            return EtiquetaUiCobrosHogarProtegido;
        }

        return nombreEtiquetaParametro;
    }

    private static (int, int) ClaveAnioMes(DateTime primerDiaMesCalendario) =>
        (primerDiaMesCalendario.Year, primerDiaMesCalendario.Month);

    private readonly record struct MapasYMetaPuntos(
        Dictionary<int, decimal> MapaVentaNueva,
        Dictionary<int, decimal> MapaUpgrade,
        Dictionary<int, decimal> MapaGrupoNueva,
        Dictionary<int, decimal> MapaGrupoUpgrade,
        Dictionary<int, decimal> MapaProductoNueva,
        Dictionary<int, decimal> MapaProductoUpgrade,
        decimal? MetaRespaldo);

    private static MapasYMetaPuntos ConstruirMapasYMeta(IReadOnlyList<ParametroIncentivoDto> parametros)
    {
        var (mapaVentaNueva, mapaUpgrade, mapaGrupoNueva, mapaGrupoUpgrade, mapaProductoNueva, mapaProductoUpgrade) =
            IncentivoParametrosPlanDesdeListaHelper.ConstruirMapasPuntosPorPlanDesdeParametros(parametros);
        decimal? metaRespaldo = IncentivoParametrosPlanDesdeListaHelper.IntentarObtenerDecimalParametroPresupuesto(
                parametros,
                IncentivosPorAgenciaParametrizacionConstantes.ParametroMetaPuntosGerenteNivel1,
                out var metaLeida)
            ? metaLeida
            : null;

        return new MapasYMetaPuntos(
            mapaVentaNueva,
            mapaUpgrade,
            mapaGrupoNueva,
            mapaGrupoUpgrade,
            mapaProductoNueva,
            mapaProductoUpgrade,
            metaRespaldo);
    }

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

    private static (decimal SumPc, decimal SumPcma, int CntPc, int CntPcma, decimal SumCobradosEnPeriodoSiDigitalizado)
        SumarPuntosYContarVentasDetallePorCriterio(
            List<VentaConPrimeraCuotaCubPorRangoLectura> filasJoin,
            PeriodoVentasRealizadas periodo,
            IncentivosPorAgenciaAgrupacionCriterioCub criterio,
            MapasYMetaPuntos mapasYMeta,
            IReadOnlySet<Guid>? idsConNumeroCertificadoParaRubroCalculadora,
            IReadOnlySet<Guid>? idsVentasParaAcumularCobradosComoDigitalizado)
    {
        decimal sumPc = 0;
        decimal sumPcma = 0;
        var cntPc = 0;
        var cntPcma = 0;
        decimal sumCobradosDigit = 0;
        foreach (var filaJoin in filasJoin)
        {
            if (!IncentivosPorAgenciaAgrupacionProductoVentasFiltroHelper.FilaCumpleCriterioAgrupacionCub(
                    filaJoin,
                    criterio))
            {
                continue;
            }

            var dto = CalcularPuntosVentaRealizada(
                filaJoin,
                periodo,
                mapasYMeta,
                idsConNumeroCertificadoParaRubroCalculadora);
            sumPc += dto.PuntosCobrados;
            sumPcma += dto.PuntosCobradosMesesAnteriores;
            if (dto.PuntosCobrados != 0m)
            {
                cntPc++;
            }

            if (dto.PuntosCobradosMesesAnteriores != 0m)
            {
                cntPcma++;
            }

            if (idsVentasParaAcumularCobradosComoDigitalizado != null
                && idsVentasParaAcumularCobradosComoDigitalizado.Contains(filaJoin.IdVentas))
            {
                sumCobradosDigit += dto.PuntosCobrados + dto.PuntosCobradosMesesAnteriores;
            }
        }

        return (sumPc, sumPcma, cntPc, cntPcma, sumCobradosDigit);
    }

    private static VentaRealizadaPuntosDto CalcularPuntosVentaRealizada(
        VentaConPrimeraCuotaCubPorRangoLectura filaJoin,
        PeriodoVentasRealizadas periodo,
        MapasYMetaPuntos mapasYMeta,
        IReadOnlySet<Guid>? idsConNumeroCertificadoParaRubroCalculadora)
    {
        var venta = VentaPrimeraCuotaCubPorRangoMapeoHelper.CrearVentaParaCalculoPuntos(filaJoin);
        var cub = VentaPrimeraCuotaCubPorRangoMapeoHelper.CrearLecturaCubDesdeFilaJoin(filaJoin);
        var tieneNumeroCertificado = idsConNumeroCertificadoParaRubroCalculadora?.Contains(filaJoin.IdVentas) ?? false;
        return VentaRealizadaPuntosCalculadora.Calcular(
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
    }
}
