using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.CadenaResponsabilidad;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;
using ZonificacionVentaEntidad = SaludSa.Ventas.Core.ZonificacionVenta.Entidades.ZonificacionVenta;

namespace SaludSa.Ventas.Infraestructura.Incentivos.ManejadoresTablaIncentivosPorAgencia;

/// <summary>
/// Carga por mes el número de ejecutivos alineado a CUB; las ventas del detalle y métricas de puntos se obtienen con
/// <see cref="IVentaRepositorio.ListarVentasConPrimeraCuotaCubPorRangoFechaVentaAsync"/> (join <c>Ventas</c> / <c>TEMP_HIS_CUB_PRIMER_CUOTA</c>, filtro por <c>FechaVenta</c> del mes).
/// <c>puntosCobradosPeriodo</c> como suma de puntos cobrados en el mes según planes (parametrización + catálogo) vía <see cref="VentaRealizadaPuntosCalculadora"/> (misma regla que el detalle por ejecutivo), no como conteo de filas CUB.
/// La meta del período según <c>IncentivoParametros</c>
/// (modelo Internacional: <c>MetaPuntosGerenteNivel1</c> × ejecutivos del mes; alternativas en monto)
/// y el cumplimiento respecto a ventas/puntos del período; filtra lugares por región/zona (gRPC Usuarios) y agencia;
/// puntos no digitalizados, cobrados y digitalizados pagados con <see cref="VentaRealizadaPuntosCalculadora"/> (CUB + planes).
/// </summary>
public partial class ManejadorCargaDatosFuenteIncentivosPorAgencia : IIncentivosPorAgenciaTablaManejador
{
    private const int OrdenEjecucion = 50;
    private const string ClaveLogIdCompania = "IdCompania";
    private const string MensajeErrorCargaEjecutivos =
        "Error al calcular el número de ejecutivos por ventas del mes para incentivos por agencia.";

    private readonly IZonificacionVentaRepositorio _zonificacionVentaRepositorio;
    private readonly IParametrizacionIncentivoRepositorio _parametrizacionIncentivoRepositorio;
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IServicioUsuarios _servicioUsuarios;
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el manejador con repositorio de zonificación, servicio de usuarios (jerarquía de lugares), catálogos de planes y logger.
    /// </summary>
    public ManejadorCargaDatosFuenteIncentivosPorAgencia(
        IZonificacionVentaRepositorio zonificacionVentaRepositorio,
        IParametrizacionIncentivoRepositorio parametrizacionIncentivoRepositorio,
        IVentaRepositorio ventaRepositorio,
        IServicioUsuarios servicioUsuarios,
        IServicioCatalogos servicioCatalogos,
        ILoggerPort loggerEventGrid)
    {
        _zonificacionVentaRepositorio = zonificacionVentaRepositorio
            ?? throw new ArgumentNullException(nameof(zonificacionVentaRepositorio));
        _parametrizacionIncentivoRepositorio = parametrizacionIncentivoRepositorio
            ?? throw new ArgumentNullException(nameof(parametrizacionIncentivoRepositorio));
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _servicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public int Orden => OrdenEjecucion;

    /// <inheritdoc />
    public async Task ManejarAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contexto);
        cancellationToken.ThrowIfCancellationRequested();

        var solicitud = contexto.Solicitud;

        var (tieneCompania, idCompania) = await ResolverIdTenantParaConsultaAsync(solicitud, cancellationToken)
            .ConfigureAwait(false);
        if (!tieneCompania)
        {
            _loggerEventGrid.Info(
                "Consulta incentivos por agencia sin IdTenant/IdCompania resuelto (idAffinity, idTenant o GUID de compañía); NumeroEjecutivos permanece en cero.",
                new Dictionary<string, string>
                {
                    { "IdTenant", solicitud.IdTenant },
                    { "IdAffinity", solicitud.IdAffinity ?? string.Empty }
                });
            return;
        }

        try
        {
            await ProcesarCargaFuenteIncentivosPorAgenciaAsync(
                contexto,
                idCompania,
                solicitud,
                cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _loggerEventGrid.Error(MensajeErrorCargaEjecutivos, ex, new Dictionary<string, string>
            {
                { ClaveLogIdCompania, idCompania.ToString() }
            });
            throw new ErrorOperacionException(MensajeErrorCargaEjecutivos, ex);
        }
    }

    /// <summary>
    /// Resuelve lugares, parametrización y datos auxiliares; rellena métricas y ventas por fila mensual.
    /// </summary>
    private async Task ProcesarCargaFuenteIncentivosPorAgenciaAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        Guid idCompania,
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        CancellationToken cancellationToken)
    {
        var idsLugarFiltrados = await ResolverIdsLugarSegunFiltrosAsync(
            idCompania,
            solicitud,
            cancellationToken).ConfigureAwait(false);

        if (idsLugarFiltrados.Count == 0)
        {
            contexto.VentasPrimeraCuotaCubPorMesAgrupadas = new List<VentasPrimeraCuotaCubPorMesLectura>();
            _loggerEventGrid.Info(
                "Incentivos por agencia: tras aplicar filtros no quedó ningún IdLugar con zonificación activa para la compañía; NumeroEjecutivos y métricas dependientes quedan en cero. Revise región/zona/agencia, idLugar y que existan filas en ZonificacionVenta.",
                new Dictionary<string, string>
                {
                    { ClaveLogIdCompania, idCompania.ToString() }
                });
            return;
        }

        var incluirDetalleVentasPorEjecutivo =
            IncentivosPorAgenciaDetalleVentasHelper.DebeIncluirListaVentasPorEjecutivo(solicitud);
        var propiedadesDiagnosticoFlujoVentas =
            IncentivosPorAgenciaDetalleVentasHelper.ConstruirPropiedadesDiagnosticoFlujoVentas(solicitud);
        propiedadesDiagnosticoFlujoVentas[ClaveLogIdCompania] = idCompania.ToString();
        propiedadesDiagnosticoFlujoVentas["IdsLugarFiltradosCount"] =
            idsLugarFiltrados.Count.ToString(CultureInfo.InvariantCulture);
        _loggerEventGrid.Info(
            "Incentivos por agencia: diagnóstico flujo colección ventas (DetallePorVendedor vs ResumenPorSucursal).",
            propiedadesDiagnosticoFlujoVentas);
        List<ZonificacionVentaEntidad>? zonificacionesParaDetalleVentas = null;
        if (incluirDetalleVentasPorEjecutivo)
        {
            zonificacionesParaDetalleVentas = await _zonificacionVentaRepositorio
                .ConsultarTodosAsync(
                    new ConsultarZonificacionVentaFiltros(IdCompania: idCompania, Activo: true),
                    cancellationToken)
                .ConfigureAwait(false);
        }

        var fechaVigenciaParametros = DateOnly.FromDateTime(solicitud.FechaInicio!.Value);
        var parametrosIncentivo = await _parametrizacionIncentivoRepositorio
            .ObtenerParametrosPorCodigoIncentivoAsync(
                IncentivosPorAgenciaParametrizacionConstantes.CodigoIncentivo,
                idCompania,
                fechaVigenciaParametros,
                cancellationToken)
            .ConfigureAwait(false);
        IReadOnlyDictionary<int, PlanCompletoInfo>? planesCatalogo = null;
        var (idAffinityNegocio, encontradoAffinity, _) = await _servicioUsuarios
            .ObtenerIdAffinityPorCompaniaAsync(idCompania, cancellationToken)
            .ConfigureAwait(false);
        if (encontradoAffinity && idAffinityNegocio.HasValue && idAffinityNegocio.Value > 0)
        {
            var planesDict = await _servicioCatalogos
                .ObtenerPlanesCompletosAsync(idAffinityNegocio.Value, cancellationToken)
                .ConfigureAwait(false);
            if (planesDict.Count > 0)
            {
                planesCatalogo = planesDict;
            }
        }

        var (puntosPorPlan, puntosUpgradePorPlan) =
            IncentivoParametrosPlanDesdeListaHelper.ConstruirMapasPuntosPorPlanDesdeParametros(
                parametrosIncentivo,
                planesCatalogo);

        var hayMetaPuntosNivel1 = IncentivoParametrosPlanDesdeListaHelper.IntentarObtenerDecimalParametroPresupuesto(
            parametrosIncentivo,
            IncentivosPorAgenciaParametrizacionConstantes.ParametroMetaPuntosGerenteNivel1,
            out var metaPuntosNivel1);
        var hayMetaMensual = IncentivoParametrosPlanDesdeListaHelper.IntentarObtenerDecimalParametroPresupuesto(
            parametrosIncentivo,
            IncentivosPorAgenciaParametrizacionConstantes.ParametroMetaVentasMensualAgencia,
            out var metaMensualAgencia);
        var hayMetaPorEjecutivo = IncentivoParametrosPlanDesdeListaHelper.IntentarObtenerDecimalParametroPresupuesto(
            parametrosIncentivo,
            IncentivosPorAgenciaParametrizacionConstantes.ParametroMetaVentasPorEjecutivo,
            out var metaUnitariaPorEjecutivo);

        var meses = EnumerarPrimerDiaDeCadaMes(
            solicitud.FechaInicio!.Value,
            solicitud.FechaFin!.Value).ToList();

        var filasMensuales = contexto.Filas.Where(f => !f.EsFilaTotales).ToList();
        var limite = Math.Min(meses.Count, filasMensuales.Count);
        var incluirResumenVentasPorAgencia =
            IncentivosPorAgenciaDetalleVentasHelper.DebeIncluirResumenVentasPorAgencia(solicitud);
        Dictionary<(Guid IdLugar, DateTime PrimerDiaMes), int>? mapaEjecutivosPorLugarYMesEnRango = null;
        Dictionary<Guid, string>? nombresLugaresResumenEjecutivo = null;
        Dictionary<Guid, Guid>? lugarIdZonaResumenEjecutivo = null;
        Dictionary<Guid, (string? Nombre, string? RutaJerarquia)>? zonasConRutaResumenEjecutivo = null;
        if (incluirResumenVentasPorAgencia)
        {
            mapaEjecutivosPorLugarYMesEnRango = await ConstruirMapaVendedoresDistintosPorLugarYMesesDelRangoAsync(
                idCompania,
                idsLugarFiltrados,
                meses,
                cancellationToken).ConfigureAwait(false);
            nombresLugaresResumenEjecutivo = await _servicioUsuarios
                .ObtenerNombresLugaresAsync(idsLugarFiltrados, idCompania, cancellationToken)
                .ConfigureAwait(false);
            lugarIdZonaResumenEjecutivo = await _servicioUsuarios
                .ObtenerIdZonaPorIdsLugarAsync(idsLugarFiltrados, cancellationToken)
                .ConfigureAwait(false);
            var idsZonasResumen = lugarIdZonaResumenEjecutivo.Values.Where(z => z != Guid.Empty).Distinct().ToList();
            zonasConRutaResumenEjecutivo = idsZonasResumen.Count > 0
                ? await _servicioUsuarios
                    .ObtenerZonasConRutaAsync(idsZonasResumen, idCompania, cancellationToken)
                    .ConfigureAwait(false)
                : new Dictionary<Guid, (string? Nombre, string? RutaJerarquia)>();
        }

        var idsLugarFiltradosLista = idsLugarFiltrados as List<Guid> ?? idsLugarFiltrados.ToList();
        await PrecargarVentasPrimeraCuotaCubPorPeriodoEnContextoAsync(
            contexto,
            idCompania,
            solicitud,
            idsLugarFiltradosLista,
            cancellationToken).ConfigureAwait(false);

        await AplicarFiltroZonaYDistribucionVentasCubEnContextoAsync(
            contexto,
            idCompania,
            solicitud,
            cancellationToken).ConfigureAwait(false);

        await RellenarMetricasFilasMensualesIncentivosPorAgenciaAsync(
            new ContextoRellenarMetricasFilasMensualesIncentivosPorAgencia(
                idCompania,
                idsLugarFiltradosLista,
                incluirDetalleVentasPorEjecutivo,
                zonificacionesParaDetalleVentas,
                puntosPorPlan,
                puntosUpgradePorPlan,
                hayMetaPuntosNivel1,
                metaPuntosNivel1,
                hayMetaMensual,
                metaMensualAgencia,
                hayMetaPorEjecutivo,
                metaUnitariaPorEjecutivo,
                meses,
                filasMensuales,
                limite,
                incluirResumenVentasPorAgencia,
                mapaEjecutivosPorLugarYMesEnRango,
                nombresLugaresResumenEjecutivo,
                lugarIdZonaResumenEjecutivo,
                zonasConRutaResumenEjecutivo,
                contexto.VentasPrimeraCuotaCubPorMesAgrupadas),
            cancellationToken).ConfigureAwait(false);
    }

    private static async Task PrecargarVentasPrimeraCuotaCubPorPeriodoEnContextoAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        Guid idCompania,
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        List<Guid> idsLugarFiltradosLista,
        CancellationToken cancellationToken)
    {
        if (contexto.VentasPeriodoServicio == null)
        {
            throw new InvalidOperationException(
                "Falta IVentasPeriodoServicio en el contexto de construcción de incentivos por agencia.");
        }

        contexto.VentasPrimeraCuotaCubPorMesAgrupadas =
            await contexto.VentasPeriodoServicio
                .ObtenerVentasPrimeraCuotaCubAgrupadasPorMesAsync(
                    idCompania,
                    idsLugarFiltradosLista,
                    solicitud.FechaInicio!.Value.Date,
                    solicitud.FechaFin!.Value.Date,
                    completarMesesVaciosEnRango: true,
                    cancellationToken)
                .ConfigureAwait(false);
    }

    private async Task AplicarFiltroZonaYDistribucionVentasCubEnContextoAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        Guid idCompania,
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        CancellationToken cancellationToken)
    {
        var agrupadas = contexto.VentasPrimeraCuotaCubPorMesAgrupadas;
        if (agrupadas == null || agrupadas.Count == 0)
        {
            contexto.DistribucionPrimeraCuotaCubPorZona = new List<VentasPrimeraCuotaCubPorZonaConteoLectura>();
            return;
        }

        var planas = agrupadas.SelectMany(m => m.Filas).ToList();
        if (planas.Count == 0)
        {
            contexto.DistribucionPrimeraCuotaCubPorZona = new List<VentasPrimeraCuotaCubPorZonaConteoLectura>();
            return;
        }

        var idsLugar = planas.Select(f => f.IdLugar).Where(id => id != Guid.Empty).Distinct().ToList();
        var lugarIdZona = await _servicioUsuarios
            .ObtenerIdZonaPorIdsLugarAsync(idsLugar, cancellationToken)
            .ConfigureAwait(false);
        var idsZonas = lugarIdZona.Values.Where(z => z != Guid.Empty).Distinct().ToList();
        var zonasConRuta = idsZonas.Count > 0
            ? await _servicioUsuarios
                .ObtenerZonasConRutaAsync(idsZonas, idCompania, cancellationToken)
                .ConfigureAwait(false)
            : new Dictionary<Guid, (string? Nombre, string? RutaJerarquia)>();

        var criteriosZona = await ResolverTextosJerarquiaDesdeListaAsync(solicitud.Zona, cancellationToken)
            .ConfigureAwait(false);
        var filtradas = VentasPrimeraCuotaCubPorZonaPeriodoHelper.FiltrarFilasCubPorCriteriosZona(
            planas,
            lugarIdZona,
            zonasConRuta,
            criteriosZona);

        contexto.VentasPrimeraCuotaCubPorMesAgrupadas = VentaPrimeraCuotaCubPorRangoAgrupacionPorMesHelper
            .AgruparPorMesCalendarioFechaVentaCompletandoRango(
                filtradas,
                solicitud.FechaInicio!.Value.Date,
                solicitud.FechaFin!.Value.Date);

        contexto.DistribucionPrimeraCuotaCubPorZona = VentasPrimeraCuotaCubPorZonaPeriodoHelper
            .CalcularDistribucionConteoPorZona(filtradas, lugarIdZona, zonasConRuta);
    }

    /// <summary>
    /// Por cada mes del rango, consulta repositorios, asigna métricas a la fila y opcionalmente construye el detalle de ventas.
    /// </summary>
    private async Task RellenarMetricasFilasMensualesIncentivosPorAgenciaAsync(
        ContextoRellenarMetricasFilasMensualesIncentivosPorAgencia parametros,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(parametros);
        for (var i = 0; i < parametros.Limite; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var primerDia = parametros.Meses[i];
            var conteo = await _ventaRepositorio
                .ContarVendedoresDistintosPorVentasCompletadasConAffinityYCubPrimeraCuotaPorLugaresYMesAsync(
                    parametros.IdCompania,
                    parametros.IdsLugarFiltrados,
                    primerDia,
                    cancellationToken)
                .ConfigureAwait(false);
            parametros.FilasMensuales[i].NumeroEjecutivos = conteo;
            var ventasPeriodo = await _ventaRepositorio
                .ContarVentasCompletadasConContratoAffinityPorLugaresYMesAsync(
                    parametros.IdCompania,
                    parametros.IdsLugarFiltrados,
                    primerDia,
                    cancellationToken)
                .ConfigureAwait(false);
            parametros.FilasMensuales[i].VentasPeriodo = ventasPeriodo;
            IReadOnlyList<VentaConPrimeraCuotaCubPorRangoLectura>? filasCubPrecargadasMes = null;
            if (parametros.LecturasCubPorMes != null)
            {
                filasCubPrecargadasMes = VentaPrimeraCuotaCubPorRangoAgrupacionPorMesHelper
                    .ObtenerFilasParaPrimerDiaMesCalendario(parametros.LecturasCubPorMes, primerDia);
            }

            var acumPuntosDetalleMes = await AcumularMetricasPuntosDetallePorLugarMesAsync(
                    parametros.IdCompania,
                    parametros.IdsLugarFiltrados,
                    primerDia,
                    parametros.PuntosPorPlan,
                    parametros.PuntosUpgradePorPlan,
                    parametros.HayMetaPuntosNivel1 ? parametros.MetaPuntosNivel1 : (decimal?)null,
                    filasCubPrecargadasMes,
                    cancellationToken)
                .ConfigureAwait(false);
            var sumaPuntosCobradosEnPeriodo = acumPuntosDetalleMes.PuntosCobradosEnPeriodoPorLugar.Values.Sum();
            var sumaPuntosDigitalizadosPagadosEnPeriodo =
                acumPuntosDetalleMes.PuntosDigitalizadosPagadosEnPeriodoPorLugar.Values.Sum();
            parametros.FilasMensuales[i].PuntosCobradosPeriodo = sumaPuntosCobradosEnPeriodo;
            parametros.FilasMensuales[i].PuntosDigitalizadosPeriodo = sumaPuntosDigitalizadosPagadosEnPeriodo;
            var metaPeriodo = ResolverMetaPeriodoSegunParametrizacion(
                parametros.HayMetaPuntosNivel1,
                parametros.MetaPuntosNivel1,
                parametros.HayMetaMensual,
                parametros.MetaMensualAgencia,
                parametros.HayMetaPorEjecutivo,
                parametros.MetaUnitariaPorEjecutivo,
                conteo);
            parametros.FilasMensuales[i].MetaPeriodo = metaPeriodo;
            parametros.FilasMensuales[i].Cumplimiento = CumplimientoIncentivosPorAgenciaFormateador.Formatear(
                parametros.FilasMensuales[i].VentasPeriodo,
                metaPeriodo);
            if (parametros.IncluirDetalleVentasPorEjecutivo && parametros.ZonificacionesParaDetalleVentas != null)
            {
                parametros.FilasMensuales[i].Ventas = await ConstruirListaVentasRealizadasPorEjecutivoMesAsync(
                    new ContextoConstruccionVentasRealizadasPorEjecutivoMes(
                        parametros.IdCompania,
                        parametros.IdsLugarFiltrados,
                        primerDia,
                        parametros.PuntosPorPlan,
                        parametros.PuntosUpgradePorPlan,
                        parametros.HayMetaPuntosNivel1 ? parametros.MetaPuntosNivel1 : (decimal?)null,
                        parametros.ZonificacionesParaDetalleVentas!,
                        filasCubPrecargadasMes),
                    cancellationToken).ConfigureAwait(false);
            }
            else if (parametros.IncluirResumenVentasPorAgencia)
            {
                var contextoResumen = new ContextoConstruccionResumenVentasPorAgenciaMes(
                    parametros.IdCompania,
                    AsegurarListaMaterializada(parametros.IdsLugarFiltrados),
                    primerDia,
                    AsegurarListaMaterializada(parametros.Meses),
                    new MapasJerarquiaResumenVentasAgencia(
                        parametros.MapaEjecutivosPorLugarYMesEnRango!,
                        parametros.NombresLugaresResumenEjecutivo!,
                        parametros.LugarIdZonaResumenEjecutivo!,
                        parametros.ZonasConRutaResumenEjecutivo!),
                    new MapasPuntosPlanResumenVentasAgencia(parametros.PuntosPorPlan, parametros.PuntosUpgradePorPlan),
                    new MetasParametrizacionResumenVentasAgencia(
                        parametros.HayMetaPuntosNivel1,
                        parametros.MetaPuntosNivel1,
                        parametros.HayMetaMensual,
                        parametros.MetaMensualAgencia,
                        parametros.HayMetaPorEjecutivo,
                        parametros.MetaUnitariaPorEjecutivo),
                    acumPuntosDetalleMes.PuntosNoDigitalizadosPorLugar,
                    acumPuntosDetalleMes.PuntosCobradosEnPeriodoPorLugar,
                    acumPuntosDetalleMes.PuntosDigitalizadosPagadosEnPeriodoPorLugar);
                parametros.FilasMensuales[i].Ventas = await ConstruirListaResumenVentasPorAgenciaMesAsync(
                    contextoResumen,
                    cancellationToken).ConfigureAwait(false);
            }

            if (i == 0)
            {
                RegistrarDiagnosticoPrimeraFilaMensualIncentivosPorAgencia(
                    parametros.IdCompania,
                    parametros.IncluirDetalleVentasPorEjecutivo,
                    parametros.FilasMensuales[i]);
            }
        }
    }

    /// <summary>
    /// Escribe en log y consola el diagnóstico de la primera fila mensual tras construir ventas.
    /// </summary>
    private void RegistrarDiagnosticoPrimeraFilaMensualIncentivosPorAgencia(
        Guid idCompania,
        bool incluirDetalleVentasPorEjecutivo,
        FilaTablaIncentivosPorAgenciaDto filaPrimerMes)
    {
        var ventasPrimerMes = filaPrimerMes.Ventas;
        var textoVentasLineas = ventasPrimerMes == null
            ? "null"
            : ventasPrimerMes.Count.ToString(CultureInfo.InvariantCulture);
        var propiedadesPrimerMesVentas = new Dictionary<string, string>
        {
            { ClaveLogIdCompania, idCompania.ToString() },
            {
                "IncluirDetalleVentasPorEjecutivo",
                incluirDetalleVentasPorEjecutivo.ToString(CultureInfo.InvariantCulture)
            },
            { "VentasLineasPrimerMes", textoVentasLineas },
            {
                "VentasPeriodoPrimerMes",
                filaPrimerMes.VentasPeriodo.ToString(CultureInfo.InvariantCulture)
            },
            {
                "NumeroEjecutivosPrimerMes",
                filaPrimerMes.NumeroEjecutivos.ToString(CultureInfo.InvariantCulture)
            }
        };
        _loggerEventGrid.Info(
            "Incentivos por agencia: primera fila mensual tras construir ventas.",
            propiedadesPrimerMesVentas);
    }

    private async Task<IReadOnlyList<Guid>> ResolverIdsLugarSegunFiltrosAsync(
        Guid idCompania,
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        CancellationToken cancellationToken)
    {
        var zonificaciones = await _zonificacionVentaRepositorio
            .ConsultarTodosAsync(
                new ConsultarZonificacionVentaFiltros(IdCompania: idCompania, Activo: true),
                cancellationToken)
            .ConfigureAwait(false);

        var idsLugaresConAsignacion = zonificaciones
            .Select(z => z.IdLugar)
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();

        if (idsLugaresConAsignacion.Count == 0)
        {
            return Array.Empty<Guid>();
        }

        var idsSolicitadosExplicitos = ParsearGuidsDesdeCadenas(solicitud.IdLugar);
        if (idsSolicitadosExplicitos.Count > 0)
        {
            var permitidos = idsLugaresConAsignacion.ToHashSet();
            var intersectados = idsSolicitadosExplicitos.Where(permitidos.Contains).ToList();
            return intersectados;
        }

        var lugarIdZona = await _servicioUsuarios
            .ObtenerIdZonaPorIdsLugarAsync(idsLugaresConAsignacion, cancellationToken)
            .ConfigureAwait(false);

        var idsZonas = lugarIdZona.Values.Distinct().ToList();
        var zonasConRuta = await _servicioUsuarios
            .ObtenerZonasConRutaAsync(idsZonas, idCompania, cancellationToken)
            .ConfigureAwait(false);

        var criteriosRegion = await ResolverTextosJerarquiaDesdeListaAsync(solicitud.Region, cancellationToken)
            .ConfigureAwait(false);
        var criteriosZona = await ResolverTextosJerarquiaDesdeListaAsync(solicitud.Zona, cancellationToken)
            .ConfigureAwait(false);

        var porJerarquia = idsLugaresConAsignacion
            .Where(id =>
            {
                if (!lugarIdZona.TryGetValue(id, out var idZona))
                {
                    return false;
                }

                if (!zonasConRuta.TryGetValue(idZona, out var datosZona))
                {
                    return false;
                }

                return IncentivosPorAgenciaJerarquiaGeograficaFiltroHelper.CoincideRutaJerarquiaConCriteriosRegionYZona(
                    datosZona.RutaJerarquia ?? datosZona.Nombre,
                    criteriosRegion,
                    criteriosZona);
            })
            .ToHashSet();

        if (porJerarquia.Count == 0)
        {
            return Array.Empty<Guid>();
        }

        var permitidosJerarquia = porJerarquia;
        var refinado = await ResolverLugaresDesdeListaAgenciaAsync(
                idCompania,
                solicitud.Agencia,
                permitidosJerarquia,
                cancellationToken)
            .ConfigureAwait(false);

        if (refinado != null)
        {
            return refinado;
        }

        if (!ListaAgenciaEsSoloTodas(solicitud.Agencia))
        {
            _loggerEventGrid.Info(
                "Agencia: valores no resueltos como GUID o IdAffinity; se aplican todos los lugares que coinciden con región y zona.",
                new Dictionary<string, string>());
        }

        return porJerarquia.ToList();
    }

    private async Task<List<string>> ResolverTextosJerarquiaDesdeListaAsync(
        List<string>? valores,
        CancellationToken cancellationToken)
    {
        if (valores == null || valores.Count == 0)
        {
            return new List<string>();
        }

        var salida = new List<string>();
        foreach (var v in valores)
        {
            if (string.IsNullOrWhiteSpace(v) || IncentivosPorAgenciaJerarquiaGeograficaFiltroHelper.EsValorFiltroTodas(v))
            {
                continue;
            }

            if (int.TryParse(v.AsSpan().Trim(), out var aff) && aff > 0)
            {
                var nombre = await _servicioUsuarios
                    .ObtenerNombreZonaPorIdAffinityAsync(aff, cancellationToken)
                    .ConfigureAwait(false);
                if (!string.IsNullOrWhiteSpace(nombre))
                {
                    salida.Add(nombre);
                }
            }
            else
            {
                salida.Add(v.Trim());
            }
        }

        return salida;
    }

    /// <summary>
    /// Interpreta cada valor de la lista de agencia (GUID, id Affinity o "Todas") y devuelve los IdLugar raíz correspondientes.
    /// </summary>
    private async Task<List<Guid>> ObtenerRaicesLugarDesdeValoresAgenciaAsync(
        IReadOnlyList<string> agencia,
        CancellationToken cancellationToken)
    {
        var raices = new List<Guid>();
        foreach (var item in agencia)
        {
            if (IncentivosPorAgenciaJerarquiaGeograficaFiltroHelper.EsValorFiltroTodas(item))
            {
                continue;
            }

            if (Guid.TryParse(item.AsSpan().Trim(), out var g) && g != Guid.Empty)
            {
                raices.Add(g);
            }
            else if (int.TryParse(item.AsSpan().Trim(), out var aff) && aff > 0)
            {
                var idL = await _servicioUsuarios
                    .ObtenerIdLugarPorIdAffinityAsync(aff, cancellationToken)
                    .ConfigureAwait(false);
                if (idL.HasValue)
                {
                    raices.Add(idL.Value);
                }
            }
        }

        return raices;
    }

    private async Task<IReadOnlyList<Guid>?> ResolverLugaresDesdeListaAgenciaAsync(
        Guid idCompania,
        IReadOnlyList<string>? agencia,
        HashSet<Guid> permitidos,
        CancellationToken cancellationToken)
    {
        if (ListaAgenciaEsSoloTodas(agencia))
        {
            return null;
        }

        var raices = await ObtenerRaicesLugarDesdeValoresAgenciaAsync(agencia!, cancellationToken)
            .ConfigureAwait(false);
        if (raices.Count == 0)
        {
            return null;
        }

        var union = new HashSet<Guid>();
        foreach (var raiz in raices.Distinct())
        {
            var expandidos = await _servicioUsuarios
                .ObtenerIdsLugaresIncluyendoHijosAsync(raiz, idCompania, cancellationToken)
                .ConfigureAwait(false);
            foreach (var x in expandidos.Where(permitidos.Contains))
            {
                union.Add(x);
            }
        }

        return union.ToList();
    }

    private static bool ListaAgenciaEsSoloTodas(IReadOnlyList<string>? agencia)
    {
        return agencia == null || agencia.Count == 0
            || agencia.All(IncentivosPorAgenciaJerarquiaGeograficaFiltroHelper.EsValorFiltroTodas);
    }

    private async Task<(bool TieneCompania, Guid IdCompania)> ResolverIdTenantParaConsultaAsync(
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        CancellationToken cancellationToken)
    {
        if (IntentarGuidNoVacio(solicitud.IdCompania, out var desdeCampoCompania))
        {
            return await ResolverGuidRecibidoHaciaIdTenantZonificacionVentasAsync(desdeCampoCompania, cancellationToken)
                .ConfigureAwait(false);
        }

        if (IntentarGuidNoVacio(solicitud.CompaniaId, out var desdeCompaniaId))
        {
            return await ResolverGuidRecibidoHaciaIdTenantZonificacionVentasAsync(desdeCompaniaId, cancellationToken)
                .ConfigureAwait(false);
        }

        if (!string.IsNullOrWhiteSpace(solicitud.IdAffinity)
            && int.TryParse(solicitud.IdAffinity.AsSpan().Trim(), out var affinityCampo) && affinityCampo > 0)
        {
            var (encontrado, idTenant) = await _servicioUsuarios
                .ObtenerIdTenantPorIdAffinityAsync(affinityCampo, cancellationToken)
                .ConfigureAwait(false);
            if (encontrado && idTenant.HasValue && idTenant.Value != Guid.Empty)
            {
                return (true, idTenant.Value);
            }
        }

        var idTenantTexto = solicitud.IdTenant.AsSpan().Trim();
        if (Guid.TryParse(idTenantTexto, out var guidTenant) && guidTenant != Guid.Empty)
        {
            return (true, guidTenant);
        }

        if (int.TryParse(idTenantTexto, out var affinityTenant) && affinityTenant > 0)
        {
            var (encontrado, idTenant) = await _servicioUsuarios
                .ObtenerIdTenantPorIdAffinityAsync(affinityTenant, cancellationToken)
                .ConfigureAwait(false);
            if (encontrado && idTenant.HasValue && idTenant.Value != Guid.Empty)
            {
                return (true, idTenant.Value);
            }
        }

        return (false, Guid.Empty);
    }

    /// <summary>
    /// Convierte el GUID de body (IdTenant o IdCompania de tabla Companias) al IdTenant persistido en Ventas.ZonificacionVenta vía Usuarios (affinity → tenant).
    /// Si no se puede resolver, se usa el GUID original.
    /// </summary>
    private async Task<(bool TieneCompania, Guid IdCompania)> ResolverGuidRecibidoHaciaIdTenantZonificacionVentasAsync(
        Guid guidRecibido,
        CancellationToken cancellationToken)
    {
        var (idAffinity, encontrado, idTenantDirecto) = await _servicioUsuarios
            .ObtenerIdAffinityPorCompaniaAsync(guidRecibido, cancellationToken)
            .ConfigureAwait(false);

        if (encontrado && idTenantDirecto.HasValue && idTenantDirecto.Value != Guid.Empty)
        {
            return (true, idTenantDirecto.Value);
        }

        if (encontrado && idAffinity.HasValue && idAffinity.Value > 0)
        {
            var (okTenant, idTenant) = await _servicioUsuarios
                .ObtenerIdTenantPorIdAffinityAsync(idAffinity.Value, cancellationToken)
                .ConfigureAwait(false);

            if (okTenant && idTenant.HasValue && idTenant.Value != Guid.Empty)
            {
                return (true, idTenant.Value);
            }
        }

        return (true, guidRecibido);
    }

    private static List<Guid> ParsearGuidsDesdeCadenas(List<string>? valores)
    {
        if (valores == null || valores.Count == 0)
        {
            return new List<Guid>();
        }

        var vistos = new HashSet<Guid>();
        var resultado = new List<Guid>();
        foreach (var v in valores)
        {
            if (string.IsNullOrWhiteSpace(v))
            {
                continue;
            }

            if (Guid.TryParse(v.AsSpan().Trim(), out var g) && g != Guid.Empty && vistos.Add(g))
            {
                resultado.Add(g);
            }
        }

        return resultado;
    }

    private static bool IntentarGuidNoVacio(string? texto, out Guid guid)
    {
        guid = Guid.Empty;
        return !string.IsNullOrWhiteSpace(texto)
            && Guid.TryParse(texto.AsSpan().Trim(), out guid)
            && guid != Guid.Empty;
    }

    private static IEnumerable<DateTime> EnumerarPrimerDiaDeCadaMes(DateTime fechaInicio, DateTime fechaFin)
    {
        var inicioMes = new DateTime(fechaInicio.Year, fechaInicio.Month, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var finMes = new DateTime(fechaFin.Year, fechaFin.Month, 1, 0, 0, 0, DateTimeKind.Unspecified);
        for (var cursor = inicioMes; cursor <= finMes; cursor = cursor.AddMonths(1))
        {
            yield return cursor;
        }
    }

    /// <summary>
    /// Prioridad: <c>MetaPuntosGerenteNivel1</c> × número de ejecutivos del mes, meta mensual fija, meta unitaria × ejecutivos.
    /// </summary>
    private static decimal ResolverMetaPeriodoSegunParametrizacion(
        bool hayMetaPuntosNivel1,
        decimal metaPuntosNivel1,
        bool hayMetaMensual,
        decimal metaMensualAgencia,
        bool hayMetaPorEjecutivo,
        decimal metaUnitariaPorEjecutivo,
        int numeroEjecutivos)
    {
        if (hayMetaPuntosNivel1)
        {
            return decimal.Round(metaPuntosNivel1 * numeroEjecutivos, 2, MidpointRounding.AwayFromZero);
        }

        if (hayMetaMensual)
        {
            return metaMensualAgencia;
        }

        if (hayMetaPorEjecutivo)
        {
            return decimal.Round(metaUnitariaPorEjecutivo * numeroEjecutivos, 2, MidpointRounding.AwayFromZero);
        }

        return 0;
    }

    private async Task<Dictionary<(Guid IdLugar, DateTime PrimerDiaMes), int>> ConstruirMapaVendedoresDistintosPorLugarYMesesDelRangoAsync(
        Guid idCompania,
        IReadOnlyList<Guid> idsLugarFiltrados,
        IReadOnlyList<DateTime> primerDiaMesesDelRango,
        CancellationToken cancellationToken)
    {
        var mapa = new Dictionary<(Guid IdLugar, DateTime PrimerDiaMes), int>();
        foreach (var primerDiaMesRango in primerDiaMesesDelRango)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var porLugar = await _ventaRepositorio
                .ContarVendedoresDistintosCubPorCadaLugarEnMesAsync(
                    idCompania,
                    idsLugarFiltrados,
                    primerDiaMesRango,
                    cancellationToken)
                .ConfigureAwait(false);
            foreach (var par in porLugar)
            {
                mapa[(par.Key, primerDiaMesRango.Date)] = par.Value;
            }
        }

        return mapa;
    }

    /// <summary>
    /// Devuelve la misma instancia si ya es <c>List&lt;T&gt;</c>; en caso contrario materializa con <c>ToList()</c>.
    /// </summary>
    private static List<T> AsegurarListaMaterializada<T>(IReadOnlyList<T> items)
    {
        return items is List<T> lista ? lista : items.ToList();
    }

    /// <summary>
    /// Mapas de ejecutivos por mes, nombres de lugar y jerarquía de zonas para el resumen por agencia.
    /// </summary>
    private sealed record MapasJerarquiaResumenVentasAgencia(
        Dictionary<(Guid IdLugar, DateTime PrimerDiaMes), int> EjecutivosPorLugarYPrimerDiaMesRango,
        Dictionary<Guid, string> NombresLugares,
        Dictionary<Guid, Guid> LugarIdZona,
        Dictionary<Guid, (string? Nombre, string? RutaJerarquia)> ZonasConRuta);

    /// <summary>
    /// Puntos por plan (venta nueva y upgrade) desde parametrización de incentivos.
    /// </summary>
    private sealed record MapasPuntosPlanResumenVentasAgencia(
        Dictionary<int, decimal> PuntosPorPlan,
        Dictionary<int, decimal> PuntosUpgradePorPlan);

    /// <summary>
    /// Banderas y valores de metas del período según parámetros de incentivo.
    /// </summary>
    private sealed record MetasParametrizacionResumenVentasAgencia(
        bool HayMetaPuntosNivel1,
        decimal MetaPuntosNivel1,
        bool HayMetaMensual,
        decimal MetaMensualAgencia,
        bool HayMetaPorEjecutivo,
        decimal MetaUnitariaPorEjecutivo);

    /// <summary>
    /// Contexto para <see cref="ConstruirListaResumenVentasPorAgenciaMesAsync"/> (agrupa argumentos y evita firmas extensas).
    /// </summary>
    private sealed record ContextoConstruccionResumenVentasPorAgenciaMes(
        Guid IdCompania,
        List<Guid> IdsLugarFiltrados,
        DateTime PrimerDiaMes,
        List<DateTime> MesesDelRangoSolicitud,
        MapasJerarquiaResumenVentasAgencia MapasJerarquia,
        MapasPuntosPlanResumenVentasAgencia MapasPuntos,
        MetasParametrizacionResumenVentasAgencia Metas,
        Dictionary<Guid, decimal>? PuntosNoDigitalizadosPorLugarPrecalculado = null,
        Dictionary<Guid, decimal>? PuntosCobradosEnPeriodoPorLugarPrecalculado = null,
        Dictionary<Guid, decimal>? PuntosDigitalizadosPagadosEnPeriodoPorLugarPrecalculado = null);

    private async Task<List<IncentivoVentasMesLineaDto>> ConstruirListaResumenVentasPorAgenciaMesAsync(
        ContextoConstruccionResumenVentasPorAgenciaMes ctx,
        CancellationToken cancellationToken)
    {
        var mapasJer = ctx.MapasJerarquia;
        var mapasPt = ctx.MapasPuntos;
        var metas = ctx.Metas;

        Dictionary<Guid, decimal> puntosNoDigPorLugar;
        Dictionary<Guid, decimal> puntosCobradosEnPeriodoPorLugar;
        Dictionary<Guid, decimal> puntosDigitalizadosPagadosEnPeriodoPorLugar;
        if (ctx.PuntosNoDigitalizadosPorLugarPrecalculado != null
            && ctx.PuntosCobradosEnPeriodoPorLugarPrecalculado != null
            && ctx.PuntosDigitalizadosPagadosEnPeriodoPorLugarPrecalculado != null)
        {
            puntosNoDigPorLugar = ctx.PuntosNoDigitalizadosPorLugarPrecalculado;
            puntosCobradosEnPeriodoPorLugar = ctx.PuntosCobradosEnPeriodoPorLugarPrecalculado;
            puntosDigitalizadosPagadosEnPeriodoPorLugar = ctx.PuntosDigitalizadosPagadosEnPeriodoPorLugarPrecalculado;
        }
        else
        {
            var acum = await AcumularMetricasPuntosDetallePorLugarMesAsync(
                    ctx.IdCompania,
                    ctx.IdsLugarFiltrados,
                    ctx.PrimerDiaMes,
                    mapasPt.PuntosPorPlan,
                    mapasPt.PuntosUpgradePorPlan,
                    metas.HayMetaPuntosNivel1 ? metas.MetaPuntosNivel1 : (decimal?)null,
                    filasVentaCubPrecargadas: null,
                    cancellationToken)
                .ConfigureAwait(false);
            puntosNoDigPorLugar = acum.PuntosNoDigitalizadosPorLugar;
            puntosCobradosEnPeriodoPorLugar = acum.PuntosCobradosEnPeriodoPorLugar;
            puntosDigitalizadosPagadosEnPeriodoPorLugar = acum.PuntosDigitalizadosPagadosEnPeriodoPorLugar;
        }

        var idsOrdenados = ctx.IdsLugarFiltrados
            .OrderBy(id =>
                mapasJer.NombresLugares.TryGetValue(id, out var nombre) ? nombre : id.ToString(),
                StringComparer.OrdinalIgnoreCase)
            .ToList();

        cancellationToken.ThrowIfCancellationRequested();
        var conteosVendedoresMes = await _ventaRepositorio
            .ContarVendedoresDistintosCubPorCadaLugarEnMesAsync(
                ctx.IdCompania,
                ctx.IdsLugarFiltrados,
                ctx.PrimerDiaMes,
                cancellationToken)
            .ConfigureAwait(false);
        var conteosVentasAffinityMes = await _ventaRepositorio
            .ContarVentasAffinityCompletadasPorCadaLugarEnMesAsync(
                ctx.IdCompania,
                ctx.IdsLugarFiltrados,
                ctx.PrimerDiaMes,
                cancellationToken)
            .ConfigureAwait(false);

        var metricasPorLugar =
            new Dictionary<Guid, (int Conteo, decimal Ventas, decimal PuntosCobrados, decimal PuntosDigitalizadosPagados)>();
        foreach (var idLugar in idsOrdenados)
        {
            conteosVendedoresMes.TryGetValue(idLugar, out var conteo);
            conteosVentasAffinityMes.TryGetValue(idLugar, out var ventas);
            puntosCobradosEnPeriodoPorLugar.TryGetValue(idLugar, out var puntosCobradosPlanes);
            puntosDigitalizadosPagadosEnPeriodoPorLugar.TryGetValue(idLugar, out var puntosDigPagados);
            metricasPorLugar[idLugar] = (conteo, ventas, puntosCobradosPlanes, puntosDigPagados);
        }

        var lineas = new List<IncentivoVentasMesLineaDto>();
        foreach (var idLugar in idsOrdenados)
        {
            if (!metricasPorLugar.TryGetValue(
                    idLugar,
                    out var metricas))
            {
                metricas = (0, 0m, 0m, 0m);
            }

            var meta = ResolverMetaPeriodoSegunParametrizacion(
                metas.HayMetaPuntosNivel1,
                metas.MetaPuntosNivel1,
                metas.HayMetaMensual,
                metas.MetaMensualAgencia,
                metas.HayMetaPorEjecutivo,
                metas.MetaUnitariaPorEjecutivo,
                metricas.Conteo);
            var cumplimiento = CumplimientoIncentivosPorAgenciaFormateador.Formatear(metricas.Ventas, meta);
            mapasJer.NombresLugares.TryGetValue(idLugar, out var nombreAgencia);
            var ruta = ResolverRutaJerarquiaLugar(idLugar, mapasJer.LugarIdZona, mapasJer.ZonasConRuta);
            puntosNoDigPorLugar.TryGetValue(idLugar, out var pnd);

            var numeroEjecutivosPorMes = new List<IncentivoNumeroEjecutivosPorMesElementoDto>();
            foreach (var primerDiaMesRango in ctx.MesesDelRangoSolicitud)
            {
                mapasJer.EjecutivosPorLugarYPrimerDiaMesRango.TryGetValue(
                    (idLugar, primerDiaMesRango.Date),
                    out var ejecutivosEnMes);
                numeroEjecutivosPorMes.Add(new IncentivoNumeroEjecutivosPorMesElementoDto
                {
                    PrimerDiaMes = primerDiaMesRango,
                    EtiquetaMes = FormatearEtiquetaMesResumenEjecutivo(primerDiaMesRango),
                    NumeroEjecutivos = ejecutivosEnMes
                });
            }

            lineas.Add(new IncentivoVentasMesLineaDto
            {
                Tipo = IncentivosPorAgenciaVentasMesTipoConstantes.Ejecutivo,
                ResumenAgencia = new IncentivoResumenAgenciaMesDto
                {
                    IdLugar = idLugar,
                    CodigoAgencia = ExtraerCodigoPrefijoNumericoDesdeNombre(nombreAgencia),
                    NombreAgencia = nombreAgencia,
                    RutaJerarquia = ruta,
                    NumeroEjecutivos = metricas.Conteo,
                    NumeroEjecutivosPorMes = numeroEjecutivosPorMes,
                    MetaPeriodo = meta,
                    VentasPeriodo = metricas.Ventas,
                    PuntosCobradosPeriodo = metricas.PuntosCobrados,
                    PuntosDigitalizadosPeriodo = metricas.PuntosDigitalizadosPagados,
                    PuntosNoDigitalizadosPeriodo = pnd,
                    Cumplimiento = cumplimiento
                }
            });
        }

        return lineas;
    }

    private static string FormatearEtiquetaMesResumenEjecutivo(DateTime primerDiaDelMes)
    {
        var cultura = CultureInfo.GetCultureInfo("es-ES");
        var abreviatura = cultura.DateTimeFormat.GetAbbreviatedMonthName(primerDiaDelMes.Month);
        var mesMayusculas = cultura.TextInfo.ToUpper(abreviatura.TrimEnd('.'));
        return $"{mesMayusculas} - {primerDiaDelMes.Year}";
    }

    private static string? ResolverRutaJerarquiaLugar(
        Guid idLugar,
        Dictionary<Guid, Guid> lugarIdZona,
        Dictionary<Guid, (string? Nombre, string? RutaJerarquia)> zonasConRuta)
    {
        if (!lugarIdZona.TryGetValue(idLugar, out var idZona) || idZona == Guid.Empty)
        {
            return null;
        }

        if (!zonasConRuta.TryGetValue(idZona, out var datos))
        {
            return null;
        }

        return string.IsNullOrWhiteSpace(datos.RutaJerarquia) ? datos.Nombre : datos.RutaJerarquia;
    }

    /// <summary>
    /// Expresión regular para el prefijo numérico al inicio del nombre de agencia (timeout 100 ms).
    /// </summary>
    [GeneratedRegex(@"^\s*(\d+)", RegexOptions.CultureInvariant, 100)]
    private static partial Regex RegexPrefijoNumericoDesdeNombre();

    /// <summary>
    /// Obtiene el prefijo numérico inicial del nombre de agencia (p. ej. código en listados de Usuarios).
    /// </summary>
    internal static string? ExtraerCodigoPrefijoNumericoDesdeNombre(string? nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre))
        {
            return null;
        }

        var coincidencia = RegexPrefijoNumericoDesdeNombre().Match(nombre.Trim());
        return coincidencia.Success ? coincidencia.Groups[1].Value : null;
    }

    /// <summary>
    /// Por cada venta del mes en los lugares indicados, acumula puntos no digitalizados, puntos cobrados en el período
    /// (<see cref="VentaRealizadaPuntosDto.PuntosCobrados"/> + <see cref="VentaRealizadaPuntosDto.PuntosCobradosMesesAnteriores"/>)
    /// y puntos de plan para ventas con documento digitalizado solo si además tienen cobro en el período (misma regla que el detalle por ejecutivo).
    /// </summary>
    private async Task<(
        Dictionary<Guid, decimal> PuntosNoDigitalizadosPorLugar,
        Dictionary<Guid, decimal> PuntosCobradosEnPeriodoPorLugar,
        Dictionary<Guid, decimal> PuntosDigitalizadosPagadosEnPeriodoPorLugar)> AcumularMetricasPuntosDetallePorLugarMesAsync(
        Guid idCompania,
        IReadOnlyList<Guid> idsLugarFiltrados,
        DateTime primerDiaMes,
        Dictionary<int, decimal> puntosPorPlan,
        Dictionary<int, decimal> puntosUpgradePorPlan,
        decimal? metaPuntosNivel1,
        IReadOnlyList<VentaConPrimeraCuotaCubPorRangoLectura>? filasVentaCubPrecargadas,
        CancellationToken cancellationToken)
    {
        var acumNoDig = idsLugarFiltrados.Distinct().ToDictionary(id => id, _ => 0m);
        var acumCobrados = idsLugarFiltrados.Distinct().ToDictionary(id => id, _ => 0m);
        var acumDigitalizadosPagados = idsLugarFiltrados.Distinct().ToDictionary(id => id, _ => 0m);
        IReadOnlyList<VentaConPrimeraCuotaCubPorRangoLectura> filasVentaCub;
        if (filasVentaCubPrecargadas != null)
        {
            filasVentaCub = filasVentaCubPrecargadas;
        }
        else
        {
            var fechaHastaInclusiveMes = VentaPrimeraCuotaCubRangoFechasHelper.ObtenerUltimoDiaMesCalendarioInclusive(primerDiaMes);
            filasVentaCub = await _ventaRepositorio
                .ListarVentasConPrimeraCuotaCubPorRangoFechaVentaAsync(
                    idCompania,
                    idsLugarFiltrados,
                    primerDiaMes.Date,
                    fechaHastaInclusiveMes,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        if (filasVentaCub.Count == 0)
        {
            return (acumNoDig, acumCobrados, acumDigitalizadosPagados);
        }

        var inicioMes = primerDiaMes.Date;
        var finExcl = inicioMes.AddMonths(1);
        var idsVentasLista = filasVentaCub.Select(f => f.IdVentas).ToList();
        var digitalizadas = await _ventaRepositorio
            .ObtenerIdsVentasConCodigoDigitalizacionAsync(idsVentasLista, cancellationToken)
            .ConfigureAwait(false);

        foreach (var fila in filasVentaCub)
        {
            var venta = VentaPrimeraCuotaCubPorRangoMapeoHelper.CrearVentaParaCalculoPuntos(fila);
            var cub = VentaPrimeraCuotaCubPorRangoMapeoHelper.CrearLecturaCubDesdeFilaJoin(fila);
            var dtoPuntos = VentaRealizadaPuntosCalculadora.Calcular(
                venta,
                new PeriodoVentasRealizadas(inicioMes, finExcl),
                puntosPorPlan,
                puntosUpgradePorPlan,
                metaPuntosNivel1,
                cub,
                digitalizadas.Contains(fila.IdVentas));

            if (!acumNoDig.ContainsKey(fila.IdLugar))
            {
                continue;
            }

            acumNoDig[fila.IdLugar] += dtoPuntos.PuntosNoDigitalizados;
            acumCobrados[fila.IdLugar] += dtoPuntos.PuntosCobrados + dtoPuntos.PuntosCobradosMesesAnteriores;
            var cobradoEnPeriodo =
                dtoPuntos.PuntosCobrados + dtoPuntos.PuntosCobradosMesesAnteriores;
            if (digitalizadas.Contains(fila.IdVentas) && cobradoEnPeriodo > 0m)
            {
                var puntosPlan = VentaRealizadaPuntosCalculadora.ObtenerPuntosUnitariosPlan(
                    venta,
                    puntosPorPlan,
                    puntosUpgradePorPlan,
                    metaPuntosNivel1);
                acumDigitalizadosPagados[fila.IdLugar] += puntosPlan;
            }
        }

        return (acumNoDig, acumCobrados, acumDigitalizadosPagados);
    }

    /// <summary>
    /// Datos de consulta y parametrización para armar el detalle de ventas por ejecutivo en un mes.
    /// </summary>
    private sealed record ContextoConstruccionVentasRealizadasPorEjecutivoMes(
        Guid IdCompania,
        IReadOnlyList<Guid> IdsLugarFiltrados,
        DateTime PrimerDiaMes,
        Dictionary<int, decimal> PuntosPorPlan,
        Dictionary<int, decimal> PuntosUpgradePorPlan,
        decimal? MetaPuntosNivel1,
        IReadOnlyList<ZonificacionVentaEntidad> ZonificacionesActivas,
        IReadOnlyList<VentaConPrimeraCuotaCubPorRangoLectura>? FilasVentaCubPrecargadas = null);

    private async Task<List<IncentivoVentasMesLineaDto>> ConstruirListaVentasRealizadasPorEjecutivoMesAsync(
        ContextoConstruccionVentasRealizadasPorEjecutivoMes contexto,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(contexto);
        IReadOnlyList<VentaConPrimeraCuotaCubPorRangoLectura> filasVentaCub;
        if (contexto.FilasVentaCubPrecargadas != null)
        {
            filasVentaCub = contexto.FilasVentaCubPrecargadas;
        }
        else
        {
            var fechaHastaInclusiveMes = VentaPrimeraCuotaCubRangoFechasHelper.ObtenerUltimoDiaMesCalendarioInclusive(contexto.PrimerDiaMes);
            filasVentaCub = await _ventaRepositorio
                .ListarVentasConPrimeraCuotaCubPorRangoFechaVentaAsync(
                    contexto.IdCompania,
                    contexto.IdsLugarFiltrados,
                    contexto.PrimerDiaMes.Date,
                    fechaHastaInclusiveMes,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        if (filasVentaCub.Count == 0)
        {
            return new List<IncentivoVentasMesLineaDto>();
        }

        var inicioMes = contexto.PrimerDiaMes.Date;
        var finExcl = inicioMes.AddMonths(1);

        var idsVentasLista = filasVentaCub.Select(f => f.IdVentas).ToList();
        var digitalizadas = await _ventaRepositorio
            .ObtenerIdsVentasConCodigoDigitalizacionAsync(idsVentasLista, cancellationToken)
            .ConfigureAwait(false);

        var acumulador = new Dictionary<(Guid Vendedor, Guid Lugar), (decimal Pv, decimal Pnc, decimal Pc, decimal Pcma, decimal Pnd)>();
        foreach (var fila in filasVentaCub)
        {
            var venta = VentaPrimeraCuotaCubPorRangoMapeoHelper.CrearVentaParaCalculoPuntos(fila);
            var cub = VentaPrimeraCuotaCubPorRangoMapeoHelper.CrearLecturaCubDesdeFilaJoin(fila);
            var dtoPuntos = VentaRealizadaPuntosCalculadora.Calcular(
                venta,
                new PeriodoVentasRealizadas(inicioMes, finExcl),
                contexto.PuntosPorPlan,
                contexto.PuntosUpgradePorPlan,
                contexto.MetaPuntosNivel1,
                cub,
                digitalizadas.Contains(fila.IdVentas));

            var clave = (fila.IdVendedor, fila.IdLugar);
            acumulador.TryGetValue(clave, out var t);
            acumulador[clave] = (
                t.Pv + dtoPuntos.PuntosVendidos,
                t.Pnc + dtoPuntos.PuntosNoCobrados,
                t.Pc + dtoPuntos.PuntosCobrados,
                t.Pcma + dtoPuntos.PuntosCobradosMesesAnteriores,
                t.Pnd + dtoPuntos.PuntosNoDigitalizados);
        }

        var idsVendedores = acumulador.Keys.Select(k => k.Vendedor).Where(id => id != Guid.Empty).Distinct().ToList();
        var infoUsuarios = await _servicioUsuarios
            .ObtenerInformacionUsuariosAsync(idsVendedores, contexto.IdCompania, cancellationToken)
            .ConfigureAwait(false);

        Dictionary<Guid, string> nombresLugares = await _servicioUsuarios
            .ObtenerNombresLugaresAsync(
                acumulador.Keys.Select(k => k.Lugar).Distinct(),
                contexto.IdCompania,
                cancellationToken)
            .ConfigureAwait(false);

        var zonasPorUsuarioLugar = contexto.ZonificacionesActivas
            .Where(z => z.Activo)
            .GroupBy(z => (z.IdUsuario, z.IdLugar))
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(x => x.FechaInicioCambio ?? DateTime.MinValue).First());

        var resultado = new List<IncentivoVentasMesLineaDto>();
        foreach (var kvp in acumulador.OrderBy(x =>
                     infoUsuarios.TryGetValue(x.Key.Vendedor, out var u)
                         ? u.NombreCompleto ?? string.Empty
                         : string.Empty))
        {
            var (idVendedor, idLugar) = kvp.Key;
            var pts = kvp.Value;
            if (pts.Pv == 0 && pts.Pnc == 0 && pts.Pc == 0 && pts.Pcma == 0 && pts.Pnd == 0)
            {
                continue;
            }

            zonasPorUsuarioLugar.TryGetValue((idVendedor, idLugar), out var zonaRow);
            infoUsuarios.TryGetValue(idVendedor, out var userInfo);
            nombresLugares.TryGetValue(idLugar, out var nombreLugar);
            var identificacionVendedor = userInfo.NumeroIdentificacion;
            var idVendedorParaUi = !string.IsNullOrWhiteSpace(identificacionVendedor)
                ? identificacionVendedor.Trim()
                : idVendedor.ToString();

            resultado.Add(new IncentivoVentasMesLineaDto
            {
                Tipo = IncentivosPorAgenciaVentasMesTipoConstantes.Agencia,
                DetalleEjecutivo = new IncentivoVentaRealizadaEjecutivoDto
                {
                    IdUsuarioVendedor = idVendedor,
                    IdVendedor = idVendedorParaUi,
                    IdentificacionVendedor = identificacionVendedor,
                    NombreVendedor = userInfo.NombreCompleto,
                    Perfil = zonaRow?.CodigoPerfil,
                    IdLugar = idLugar,
                    NombreAgencia = nombreLugar,
                    ZonificacionVigenciaDesde = zonaRow?.FechaInicioCambio,
                    ZonificacionVigenciaHasta = zonaRow?.FechaFinCambio,
                    PuntosVendidos = pts.Pv,
                    PuntosNoCobrados = pts.Pnc,
                    PuntosCobrados = pts.Pc,
                    PuntosCobradosMesesAnteriores = pts.Pcma,
                    PuntosNoDigitalizados = pts.Pnd
                }
            });
        }

        return resultado;
    }

    /// <summary>
    /// Agrupa los datos necesarios para rellenar métricas y ventas en cada fila mensual de la tabla de incentivos por agencia.
    /// </summary>
    private sealed record ContextoRellenarMetricasFilasMensualesIncentivosPorAgencia(
        Guid IdCompania,
        List<Guid> IdsLugarFiltrados,
        bool IncluirDetalleVentasPorEjecutivo,
        IReadOnlyList<ZonificacionVentaEntidad>? ZonificacionesParaDetalleVentas,
        Dictionary<int, decimal> PuntosPorPlan,
        Dictionary<int, decimal> PuntosUpgradePorPlan,
        bool HayMetaPuntosNivel1,
        decimal MetaPuntosNivel1,
        bool HayMetaMensual,
        decimal MetaMensualAgencia,
        bool HayMetaPorEjecutivo,
        decimal MetaUnitariaPorEjecutivo,
        List<DateTime> Meses,
        List<FilaTablaIncentivosPorAgenciaDto> FilasMensuales,
        int Limite,
        bool IncluirResumenVentasPorAgencia,
        Dictionary<(Guid IdLugar, DateTime PrimerDiaMes), int>? MapaEjecutivosPorLugarYMesEnRango,
        Dictionary<Guid, string>? NombresLugaresResumenEjecutivo,
        Dictionary<Guid, Guid>? LugarIdZonaResumenEjecutivo,
        Dictionary<Guid, (string? Nombre, string? RutaJerarquia)>? ZonasConRutaResumenEjecutivo,
        List<VentasPrimeraCuotaCubPorMesLectura>? LecturasCubPorMes);
}
