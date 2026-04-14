using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.PuntosFinales.Venta.v1;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// API de incentivos «mis ventas»: mismos filtros geográficos y de periodo que <see cref="IncentivosPorVentasControlador"/>.
/// Las ventas en precarga no se filtran por <c>Ventas.IdVendedor</c> salvo que el cliente envíe un GUID de vendedor en <c>filtrosDinamicos</c>
/// (p. ej. <c>idUsuarioVendedor</c>). Reutiliza <see cref="IConsultarIncentivosPorAgenciaCasoDeUso"/> con precarga CUB para el desglose por agrupación.
/// La fila «Meta agencia en PUNTOS» usa la misma tubería que <see cref="IncentivosPorPuntosControlador"/> (<c>UsarEjecutivosDesdePresupuestoIncentivos</c> + meta internacional <c>MetaPuntosGerenteNivel1</c>), manteniendo la meta a nivel agencia aunque las ventas vengan filtradas por vendedor.
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1/incentivo-mis-ventas")]
[Produces("application/json")]
[Tags("Incentivos")]
public class IncentivosMisVentasControlador : VentasControladorBase
{
    private readonly ILogger<IncentivosMisVentasControlador> _loggerConsola;
    private readonly IConsultarIncentivosPorAgenciaCasoDeUso _consultarIncentivosPorAgenciaCasoDeUso;
    private readonly IConsultarIncentivosMisVentasCobrosAgrupacionDetalleCasoDeUso _consultarDetalleCobrosAgrupacionCasoDeUso;
    private readonly IParametrizacionIncentivoRepositorio _parametrizacionIncentivoRepositorio;
    private readonly IProveedorContextoPerfilZonificacionVentaPort _proveedorContextoPerfilZonificacionVenta;

    /// <summary>
    /// Inicializa el controlador con el caso de uso compartido de consulta de incentivos por agencia.
    /// </summary>
    public IncentivosMisVentasControlador(
        ILoggerPort loggerEventGrid,
        ILogger<IncentivosMisVentasControlador> loggerConsola,
        IConsultarIncentivosPorAgenciaCasoDeUso consultarIncentivosPorAgenciaCasoDeUso,
        IConsultarIncentivosMisVentasCobrosAgrupacionDetalleCasoDeUso consultarDetalleCobrosAgrupacionCasoDeUso,
        IParametrizacionIncentivoRepositorio parametrizacionIncentivoRepositorio,
        IProveedorContextoPerfilZonificacionVentaPort proveedorContextoPerfilZonificacionVenta)
        : base(loggerEventGrid)
    {
        _loggerConsola = loggerConsola ?? throw new ArgumentNullException(nameof(loggerConsola));
        _consultarIncentivosPorAgenciaCasoDeUso = consultarIncentivosPorAgenciaCasoDeUso
            ?? throw new ArgumentNullException(nameof(consultarIncentivosPorAgenciaCasoDeUso));
        _consultarDetalleCobrosAgrupacionCasoDeUso = consultarDetalleCobrosAgrupacionCasoDeUso
            ?? throw new ArgumentNullException(nameof(consultarDetalleCobrosAgrupacionCasoDeUso));
        _parametrizacionIncentivoRepositorio = parametrizacionIncentivoRepositorio
            ?? throw new ArgumentNullException(nameof(parametrizacionIncentivoRepositorio));
        _proveedorContextoPerfilZonificacionVenta = proveedorContextoPerfilZonificacionVenta
            ?? throw new ArgumentNullException(nameof(proveedorContextoPerfilZonificacionVenta));
    }

    /// <summary>
    /// Consulta incentivos «mis ventas». Cuerpo: <see cref="ConsultarIncentivosPorVentasRequest"/>
    /// (<c>idTenant</c>, <c>periodo</c>, filtros geográficos, fechas, etc.). Opcionalmente <c>filtrosDinamicos</c> con GUID de vendedor para acotar <c>Ventas.IdVendedor</c>.
    /// Opcional: <c>detalleCobrosAgrupacion</c> con <c>codigoLinea</c>, <c>claveMes</c> (<c>yyyy-MM</c>), <c>paginaDetalle</c> y <c>tamanoPaginaDetalle</c>
    /// devuelve en la misma respuesta las filas del modal en esa celda (<c>filasDetalleCobrosAgrupacion</c> + <c>paginado</c> en la celda).
    /// </summary>
    [HttpPost("consultar")]
    [ProducesResponseType(typeof(RespuestaApi<IncentivosMisVentasConsultarRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Consultar(
        [FromBody] ConsultarIncentivosPorVentasRequest? request,
        CancellationToken cancellationToken = default)
    {
        var solicitudAgencia = PrepararSolicitudIncentivosMisVentas(request, LoggerEventGrid);
        var errorValidacion = ValidarConsultarMisVentas(solicitudAgencia, request);
        if (errorValidacion != null)
        {
            return errorValidacion;
        }

        var opcionDetalle = request?.DetalleCobrosAgrupacion;

        try
        {
            RegistrarEnConsolaEntradaConsultarMisVentas(solicitudAgencia);

            var salida = await _consultarIncentivosPorAgenciaCasoDeUso
                .EjecutarAsync(solicitudAgencia, cancellationToken)
                .ConfigureAwait(false);

            RegistrarEnConsolaSalidaCasoDeUsoConsultarMisVentas(salida);

            var tramosComisionMeta = await ConstruirTramosComisionMetaMensualAsync(
                solicitudAgencia,
                cancellationToken).ConfigureAwait(false);

            var referenciasPuntosPorProducto = await ConstruirReferenciasPuntosPorProductoAsync(
                solicitudAgencia,
                cancellationToken).ConfigureAwait(false);

            var (ciudad, departamento) = IncentivosPorVentasConsultaEtiquetasGeografiaHelper
                .ResolverCiudadYDepartamentoDesdeSolicitud(solicitudAgencia);
            var (lineasCobrosMesActual, lineasCobrosMesesAnteriores) = await ConstruirLineasCobrosPorAgrupacionAsync(
                salida,
                solicitudAgencia,
                cancellationToken).ConfigureAwait(false);
            var respuesta = IncentivosMisVentasConsultarRespuestaMapeoHelper.Construir(
                salida,
                solicitudAgencia,
                ciudad,
                departamento,
                new IncentivosMisVentasConsultarRespuestaMapeoHelper.ParametrosEnriquecimientoConsultarRespuesta(
                    tramosComisionMeta,
                    referenciasPuntosPorProducto,
                    lineasCobrosMesActual,
                    lineasCobrosMesesAnteriores));

            RegistrarEnConsolaRespuestaConsultarMisVentas(
                respuesta,
                tramosComisionMeta.Count,
                referenciasPuntosPorProducto.Count,
                lineasCobrosMesActual.Count,
                lineasCobrosMesesAnteriores.Count);

            var errorDetalle = await AdjuntarDetalleCobrosAgrupacionSiSolicitadoAsync(
                opcionDetalle,
                salida,
                solicitudAgencia,
                respuesta,
                cancellationToken).ConfigureAwait(false);
            if (errorDetalle != null)
            {
                return errorDetalle;
            }

            return this.Respuesta(
                RespuestaApi<IncentivosMisVentasConsultarRespuestaDto>.Exito(
                    respuesta,
                    "Incentivos mis ventas consultados exitosamente"));
        }
        catch (Exception ex)
        {
            return ex switch
            {
                UnauthorizedAccessException uex => ManejarErrorAutorizacion(uex, "consultar incentivos mis ventas"),
                ArgumentException ae => BadRequest(ae.Message),
                InvalidOperationException ioe => BadRequest(ioe.Message),
                _ => ManejarErrorGeneral(ex, "consultar incentivos mis ventas")
            };
        }
    }

    private BadRequestObjectResult? ValidarConsultarMisVentas(
        ConsultarIncentivosPorAgenciaRequest solicitudAgencia,
        ConsultarIncentivosPorVentasRequest? request)
    {
        if (solicitudAgencia.Pagina.HasValue != solicitudAgencia.TamanoPagina.HasValue)
        {
            return BadRequest("Si se proporciona paginación, ambos 'pagina' y 'tamanoPagina' son requeridos.");
        }

        if (!EsDetalleCobrosAgrupacionOpcionalCoherente(request?.DetalleCobrosAgrupacion))
        {
            return BadRequest(
                "Para el detalle de cobros por agrupación deben enviarse juntos 'codigoLinea' y 'claveMes', u omitir el objeto 'detalleCobrosAgrupacion'.");
        }

        return null;
    }

    private static bool EsDetalleCobrosAgrupacionOpcionalCoherente(
        IncentivosMisVentasDetalleCobrosAgrupacionEnConsultaDto? detalle)
    {
        if (detalle == null)
        {
            return true;
        }

        var tieneLinea = !string.IsNullOrWhiteSpace(detalle.CodigoLinea);
        var tieneMes = !string.IsNullOrWhiteSpace(detalle.ClaveMes);
        return tieneLinea == tieneMes;
    }

    private async Task<IActionResult?> AdjuntarDetalleCobrosAgrupacionSiSolicitadoAsync(
        IncentivosMisVentasDetalleCobrosAgrupacionEnConsultaDto? opcionDetalle,
        ConsultarIncentivosPorAgenciaConsultaSalidaDto salida,
        ConsultarIncentivosPorAgenciaRequest solicitudAgencia,
        IncentivosMisVentasConsultarRespuestaDto respuesta,
        CancellationToken cancellationToken)
    {
        if (opcionDetalle == null
            || string.IsNullOrWhiteSpace(opcionDetalle.CodigoLinea)
            || string.IsNullOrWhiteSpace(opcionDetalle.ClaveMes))
        {
            return null;
        }

        var paginaDetalle = opcionDetalle.PaginaDetalle >= 1 ? opcionDetalle.PaginaDetalle : 1;
        var tamanoDetalle = opcionDetalle.TamanoPaginaDetalle >= 1 ? opcionDetalle.TamanoPaginaDetalle : 10;
        var codigoLinea = opcionDetalle.CodigoLinea.Trim();
        var claveMes = opcionDetalle.ClaveMes.Trim();
        var datosDetalle = await _consultarDetalleCobrosAgrupacionCasoDeUso
            .EjecutarConSalidaIncentivosPorAgenciaAsync(
                salida,
                solicitudAgencia,
                codigoLinea,
                claveMes,
                paginaDetalle,
                tamanoDetalle,
                cancellationToken)
            .ConfigureAwait(false);

        if (!IncentivosMisVentasConsultaAdjuntarDetalleCobrosAgrupacionHelper.IntentarAdjuntar(
                respuesta,
                codigoLinea,
                claveMes,
                datosDetalle))
        {
            return BadRequest(
                "No se encontró la celda indicada: revise 'codigoLinea' y 'claveMes' respecto a la tabla principal.");
        }

        IncentivosMisVentasConsultarRespuestaMapeoHelper.SincronizarConceptosCalculoConSecciones(respuesta);
        return null;
    }

    private async Task<IReadOnlyList<IncentivosMisVentasTramoComisionMetaDto>> ConstruirTramosComisionMetaMensualAsync(
        ConsultarIncentivosPorAgenciaRequest solicitud,
        CancellationToken cancellationToken)
    {
        if (!IntentarResolverIdCompaniaVentas(solicitud, out var idCompania))
        {
            return Array.Empty<IncentivosMisVentasTramoComisionMetaDto>();
        }

        Guid? idPerfilUsuario = null;
        if (solicitud.IdUsuarioVendedorConsulta is { } idUsuario && idUsuario != Guid.Empty)
        {
            var contexto = await _proveedorContextoPerfilZonificacionVenta
                .ObtenerParaUsuarioAsync(idUsuario, cancellationToken)
                .ConfigureAwait(false);
            idPerfilUsuario = contexto.IdPerfil;
        }

        var grupos = await _parametrizacionIncentivoRepositorio
            .ObtenerParametrosMetaValorMonetarioYCantidadVigenciaAbiertaAgrupadosPorIdPerfilAsync(
                idCompania,
                cancellationToken)
            .ConfigureAwait(false);

        var grupo = IncentivosMisVentasTramosComisionMetaDesdeParametrosHelper.SeleccionarGrupoPorIdPerfil(
            grupos,
            idPerfilUsuario);

        if (grupo == null)
        {
            return Array.Empty<IncentivosMisVentasTramoComisionMetaDto>();
        }

        return IncentivosMisVentasTramosComisionMetaDesdeParametrosHelper.MapearDesdeTramosPareados(grupo.TramosMeta);
    }

    private async Task<(IReadOnlyList<IncentivosMisVentasLineaMetricaDto> MesActual, IReadOnlyList<IncentivosMisVentasLineaMetricaDto> MesesAnteriores)>
        ConstruirLineasCobrosPorAgrupacionAsync(
            ConsultarIncentivosPorAgenciaConsultaSalidaDto salida,
            ConsultarIncentivosPorAgenciaRequest solicitud,
            CancellationToken cancellationToken)
    {
        if (!IntentarResolverIdCompaniaVentas(solicitud, out var idCompania) || !solicitud.FechaFin.HasValue)
        {
            return (Array.Empty<IncentivosMisVentasLineaMetricaDto>(), Array.Empty<IncentivosMisVentasLineaMetricaDto>());
        }

        var fechaFinDt = solicitud.FechaFin!.Value.Date;
        var fechaInicioDt = solicitud.FechaInicio?.Date ?? fechaFinDt;
        if (fechaInicioDt > fechaFinDt)
        {
            (fechaInicioDt, fechaFinDt) = (fechaFinDt, fechaInicioDt);
        }

        var fechaVigencia = DateOnly.FromDateTime(fechaFinDt);
        var fechaInicioRango = DateOnly.FromDateTime(fechaInicioDt);
        var fechaFinRango = DateOnly.FromDateTime(fechaFinDt);

        var parametros = await _parametrizacionIncentivoRepositorio
            .ObtenerParametrosPorCodigoIncentivoAsync(
                IncentivosPorAgenciaParametrizacionConstantes.CodigoIncentivo,
                idCompania,
                fechaVigencia,
                cancellationToken)
            .ConfigureAwait(false);

        var candidatosAgrupacion = await _parametrizacionIncentivoRepositorio
            .ObtenerParametrosPorCompaniaTiposParametroYRangoVigenciaAsync(
                idCompania,
                new[]
                {
                    IncentivosPorAgenciaParametrizacionConstantes.TipoParametroAgrupacionPorProducto,
                    IncentivosPorAgenciaParametrizacionConstantes.TipoParametroAgrupacionPorGrupoProducto
                },
                fechaInicioRango,
                fechaFinRango,
                cancellationToken)
            .ConfigureAwait(false);

        IncentivoParametrosListaFusionAgrupacionHelper.FusionarFilasAgrupacionSiFaltanEnLista(parametros, candidatosAgrupacion);

        var agrupadasPorMes = VentasPrimeraCuotaCubPeriodoFilasDominioDesdeRespuestaDtoHelper.MapearLista(salida.VentasPrimeraCuotaCubPorPeriodo);
        var filasMensualesTabla = salida.Filas
            .Where(f => !f.EsFilaTotales)
            .OrderBy(f => f.ReferenciaPrimerDiaMesCalendario ?? DateTime.MaxValue)
            .ToList();

        var (lineasAct, lineasAnt) = IncentivosMisVentasCobrosAgrupacionPuntosPorMesHelper
            .ConstruirLineasCobrosPorAgrupacionMesActualYMesesAnteriores(agrupadasPorMes, filasMensualesTabla, parametros);

        return (
            IncentivosMisVentasCobrosAgrupacionLineasApiMapeoHelper.MapearALineasMetricas(lineasAct),
            IncentivosMisVentasCobrosAgrupacionLineasApiMapeoHelper.MapearALineasMetricas(lineasAnt));
    }

    private async Task<IReadOnlyList<IncentivosMisVentasProductoPuntosDto>> ConstruirReferenciasPuntosPorProductoAsync(
        ConsultarIncentivosPorAgenciaRequest solicitud,
        CancellationToken cancellationToken)
    {
        if (!IntentarResolverIdCompaniaVentas(solicitud, out var idCompania))
        {
            return Array.Empty<IncentivosMisVentasProductoPuntosDto>();
        }

        var parametros = await _parametrizacionIncentivoRepositorio
            .ObtenerParametrosAgrupacionCatalogoYPuntosNumeroPuntosVigenciaAbiertaPorCompaniaAsync(
                idCompania,
                cancellationToken)
            .ConfigureAwait(false);

        var catalogo = IncentivosReferenciasCatalogoPuntosDesdeParametrosHelper.ConstruirLista(
            parametros,
            FiltroTipoFilaCatalogoAgrupacionPuntos.TipoContieneAgrupa);

        return IncentivosMisVentasReferenciasPuntosPorProductoDesdeCatalogoHelper.MapearDesdeReferenciasCatalogo(catalogo);
    }

    private static bool IntentarResolverIdCompaniaVentas(
        ConsultarIncentivosPorAgenciaRequest solicitud,
        out Guid idCompania)
    {
        idCompania = Guid.Empty;
        if (Guid.TryParse(solicitud.IdCompania, out var g1) && g1 != Guid.Empty)
        {
            idCompania = g1;
            return true;
        }

        if (Guid.TryParse(solicitud.CompaniaId, out var g2) && g2 != Guid.Empty)
        {
            idCompania = g2;
            return true;
        }

        return false;
    }

    private static ConsultarIncentivosPorAgenciaRequest PrepararSolicitudIncentivosMisVentas(
        ConsultarIncentivosPorVentasRequest? cuerpo,
        ILoggerPort loggerEventGrid)
    {
        ArgumentNullException.ThrowIfNull(loggerEventGrid);
        var baseVentas = cuerpo ?? new ConsultarIncentivosPorVentasRequest();
        var request = baseVentas.ToAgenciaRequest();
        AplicarPreparacionComunIncentivosMisVentas(request, loggerEventGrid);
        return request;
    }

    /// <summary>
    /// Alinea la solicitud de agencia con el flujo «mis ventas»: filtros dinámicos (incl. vendedor opcional), CUB y presupuesto.
    /// </summary>
    private static void AplicarPreparacionComunIncentivosMisVentas(
        ConsultarIncentivosPorAgenciaRequest request,
        ILoggerPort loggerEventGrid)
    {
        if (string.IsNullOrEmpty(request.IdCompania))
        {
            request.IdCompania = request.CompaniaId;
        }

        if (string.IsNullOrEmpty(request.CompaniaId) && !string.IsNullOrEmpty(request.IdCompania))
        {
            request.CompaniaId = request.IdCompania;
        }

        FiltrosIncentivosPorAgenciaHelper.AplicarFiltrosDinamicos(request);
        IncentivosMisVentasFiltroVendedorConsultaDinamicoHelper.AplicarIdVendedorDesdeFiltrosDinamicosSiViene(
            request,
            loggerEventGrid);
        request.ExcluirCubEnPrecargaIncentivosPorAgencia = false;
        // Misma lógica que incentivos-por-puntos: ejecutivos desde Presupuesto (Incentivos) por lugar/mes para
        // MetaPuntosGerenteNivel1 × headcount agencia en «Meta agencia en PUNTOS», no el conteo CUB filtrado a un vendedor.
        request.UsarEjecutivosDesdePresupuestoIncentivos = true;
    }

    private void RegistrarEnConsolaEntradaConsultarMisVentas(ConsultarIncentivosPorAgenciaRequest solicitud)
    {
        var resolvioCompania = IntentarResolverIdCompaniaVentas(solicitud, out var idCompania);
        var cantidadIdLugar = solicitud.IdLugar?.Count ?? 0;
        var clavesFiltrosDinamicos = solicitud.FiltrosDinamicos?.Count ?? 0;
        _loggerConsola.LogInformation(
            "[incentivo-mis-ventas/consultar] Entrada: FechaInicio={FechaInicio:o} FechaFin={FechaFin:o} Periodo={Periodo} TipoPeriodo={TipoPeriodo} " +
            "IdTenantEnc={IdTenantEnc} IdCompaniaEnc={IdCompaniaEnc} CompaniaResuelta={CompaniaResuelta} IdUsuarioVendedorEnc={IdVendedorEnc} " +
            "Pagina={Pagina} TamanoPagina={TamanoPagina} CantidadIdLugar={CantidadIdLugar} ClavesFiltrosDinamicos={ClavesFiltrosDinamicos} " +
            "ExcluirCubPrecarga={ExcluirCub} UsarEjecutivosPresupuesto={UsarPresupuesto}",
            solicitud.FechaInicio,
            solicitud.FechaFin,
            solicitud.Periodo,
            solicitud.TipoPeriodo ?? string.Empty,
            EncurtarCadenaIdentificadorParaLog(solicitud.IdTenant),
            EncurtarCadenaIdentificadorParaLog(solicitud.IdCompania ?? solicitud.CompaniaId),
            resolvioCompania,
            EncurtarGuidParaLog(solicitud.IdUsuarioVendedorConsulta),
            solicitud.Pagina,
            solicitud.TamanoPagina,
            cantidadIdLugar,
            clavesFiltrosDinamicos,
            solicitud.ExcluirCubEnPrecargaIncentivosPorAgencia,
            solicitud.UsarEjecutivosDesdePresupuestoIncentivos);
        if (resolvioCompania)
        {
            _loggerConsola.LogDebug("[incentivo-mis-ventas/consultar] IdCompania resuelto (prefijo): {Prefijo}", idCompania.ToString("N")[..8]);
        }
    }

    private void RegistrarEnConsolaSalidaCasoDeUsoConsultarMisVentas(ConsultarIncentivosPorAgenciaConsultaSalidaDto salida)
    {
        var filasTotales = salida.Filas.Count;
        var filasNoTotales = salida.Filas.Count(f => !f.EsFilaTotales);
        var mesesCub = salida.VentasPrimeraCuotaCubPorPeriodo.Count;
        var filasCub = salida.VentasPrimeraCuotaCubPorPeriodo.Sum(m => m.Filas.Count);
        _loggerConsola.LogInformation(
            "[incentivo-mis-ventas/consultar] Salida caso de uso: Filas={FilasTotales} FilasSinFilaTotales={FilasNoTotales} " +
            "MesesPrimeraCuotaCub={MesesCub} FilasDetalleCub={FilasCub} DistribucionCubPorZona={Distribucion}",
            filasTotales,
            filasNoTotales,
            mesesCub,
            filasCub,
            salida.DistribucionPrimeraCuotaCubPorZona.Count);
    }

    private void RegistrarEnConsolaRespuestaConsultarMisVentas(
        IncentivosMisVentasConsultarRespuestaDto respuesta,
        int cantidadTramosComision,
        int cantidadReferenciasProducto,
        int lineasCobrosMesActual,
        int lineasCobrosMesesAnteriores)
    {
        var t = respuesta.TotalesPeriodo;
        _loggerConsola.LogInformation(
            "[incentivo-mis-ventas/consultar] Respuesta mapeada: ColumnasMes={Columnas} Secciones={Secciones} ConceptosCalculo={Conceptos} " +
            "TramosComision={Tramos} RefsProducto={Refs} LineasCobrosMesActual={LineasAct} LineasCobrosMesesAnteriores={LineasAnt} " +
            "TotalesPeriodo: Ventas={Ventas} PuntosCobrados={PuntosCob} PuntosDigitalizados={PuntosDig} PuntosNoDig={PuntosNoDig} Meta={Meta} Cumplimiento={Cumplimiento}",
            respuesta.ColumnasMes.Count,
            respuesta.Secciones.Count,
            respuesta.ConceptosCalculo.Count,
            cantidadTramosComision,
            cantidadReferenciasProducto,
            lineasCobrosMesActual,
            lineasCobrosMesesAnteriores,
            t?.VentasPeriodo ?? 0m,
            t?.PuntosCobradosPeriodo ?? 0m,
            t?.PuntosDigitalizadosPeriodo ?? 0m,
            t?.PuntosNoDigitalizadosPeriodo ?? 0m,
            t?.MetaPeriodo ?? 0m,
            t?.Cumplimiento ?? "(null)");
    }

    private static string EncurtarCadenaIdentificadorParaLog(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return "(vacío)";
        }

        var t = valor.Trim();
        return t.Length <= 8 ? t : t[..8] + "…";
    }

    private static string EncurtarGuidParaLog(Guid? valor)
    {
        if (valor is null || valor.Value == Guid.Empty)
        {
            return "(vacío)";
        }

        return valor.Value.ToString("N")[..8] + "…";
    }
}
