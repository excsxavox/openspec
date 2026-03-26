using System.Globalization;
using System.Text.Json;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;
using Reportes.Aplicacion.Servicios;
using Reportes.Infraestructura.Exportacion.Excel;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Orquesta las consultas de facturación sin paginación y genera un Excel con la misma cabecera que <c>ventas/exportar</c> y el cuerpo de detalle de liquidación.
/// </summary>
public sealed class ExportarFacturacionDetalleLiquidacionServicio : IExportarFacturacionDetalleLiquidacionServicio
{
    private const string TituloReportePredeterminado = "REPORTE DETALLE LIQUIDACIÓN";
    private const string MensajeFechaHastaObligatoria = "El campo 'fechaHasta' es obligatorio en filtros (formato dd/MM/yyyy).";
    private const string MensajeReportePorProductoNoImplementado = "La exportación con reportePorProducto = true no está implementada.";
    private const string MensajeTodosPorHojaSinPlanes =
        "Si 'todosPorHoja' es true, debe enviarse al menos un elemento en 'planesPorHoja'.";
    private const string NombreHojaConsolidado = "Consolidado";
    private const string CaracteresInvalidosNombreHojaExcel = ":\\/?*[]";
    private const string ValorFiltroTodos = "Todos";
    private const string ClaveFiltrosNombres = "filtrosNombres";

    private static readonly JsonSerializerOptions OpcionesJsonFiltros = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly ReporteCasosDeUsoFacturacion _facturacion;
    private readonly ExcelReporteBuilder _excelBuilder;
    private readonly IObtenerDatosSponsorParaReporteServicio _obtenerDatosSponsor;
    private readonly IResolverNombresGruposProductoServicio _resolverNombresGruposProducto;
    private readonly IResolverNombresProductosServicio _resolverNombresProductos;
    private readonly IResolverNombresPlanesServicio _resolverNombresPlanes;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa el servicio con casos de uso de facturación, builder Excel, datos de sponsor, resolución de nombres para cabecera y logger.
    /// </summary>
    public ExportarFacturacionDetalleLiquidacionServicio(
        ReporteCasosDeUsoAgrupados casosDeUsoAgrupados,
        ExcelReporteBuilder excelReporteBuilder,
        IObtenerDatosSponsorParaReporteServicio obtenerDatosSponsorParaReporteServicio,
        IResolverNombresGruposProductoServicio resolverNombresGruposProducto,
        IResolverNombresProductosServicio resolverNombresProductos,
        IResolverNombresPlanesServicio resolverNombresPlanes,
        ILoggerPort logger)
    {
        _facturacion = casosDeUsoAgrupados?.Facturacion ?? throw new ArgumentNullException(nameof(casosDeUsoAgrupados));
        _excelBuilder = excelReporteBuilder ?? throw new ArgumentNullException(nameof(excelReporteBuilder));
        _obtenerDatosSponsor = obtenerDatosSponsorParaReporteServicio ?? throw new ArgumentNullException(nameof(obtenerDatosSponsorParaReporteServicio));
        _resolverNombresGruposProducto = resolverNombresGruposProducto ?? throw new ArgumentNullException(nameof(resolverNombresGruposProducto));
        _resolverNombresProductos = resolverNombresProductos ?? throw new ArgumentNullException(nameof(resolverNombresProductos));
        _resolverNombresPlanes = resolverNombresPlanes ?? throw new ArgumentNullException(nameof(resolverNombresPlanes));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta en paralelo las seis consultas de facturación (cada repositorio abre su propio contexto EF)
    /// y, si el request incluye sponsor, la obtención de nombre y logo; después arma el Excel.
    /// </summary>
    public async Task<(byte[] ArchivoBytes, int TotalRegistros)> ExportarAsync(
        ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        var filtros = DeserializarFiltros(request);
        if (string.IsNullOrWhiteSpace(filtros.FechaHasta))
            throw new ArgumentException(MensajeFechaHastaObligatoria, nameof(request));

        if (filtros.ReportePorProducto)
            throw new ArgumentException(MensajeReportePorProductoNoImplementado, nameof(request));

        if (filtros.TodosPorHoja && (filtros.PlanesPorHoja == null || filtros.PlanesPorHoja.Count == 0))
            throw new ArgumentException(MensajeTodosPorHojaSinPlanes, nameof(request));

        var consultaBase = new LiquidacionTotalesCabeceraConsultaRequest(
            filtros.FechaHasta.Trim(),
            string.IsNullOrWhiteSpace(filtros.FechaDesde) ? null : filtros.FechaDesde.Trim(),
            filtros.Productos,
            filtros.Planes,
            filtros.Sponsors,
            filtros.GrupoProducto);

        try
        {
            _excelBuilder.ConfigurarColumnaInicioContenidoExportacion(3);
            _excelBuilder.ConfigurarColumnaLogoIzquierdoCabecera(true);
            _excelBuilder.ConfigurarEstimacionAlturaFilasFiltrosCabecera(true);
            // El builder crea la hoja como "Reporte"; para este exporte siempre debe llamarse "Consolidado" (una o varias pestañas).
            _excelBuilder.RenombrarHojaActiva(NombreHojaConsolidado);

            var sponsorId = ExtraerSponsorIdDesdeRequestExportacion(request);
            Task<(string? NombreCompania, byte[]? LogoBytes)>? tSponsor = string.IsNullOrWhiteSpace(sponsorId)
                ? null
                : _obtenerDatosSponsor.ObtenerNombreYLogoAsync(sponsorId, cancellationToken);

            var titulo = string.IsNullOrWhiteSpace(request.NombreReporte)
                ? TituloReportePredeterminado
                : request.NombreReporte.Trim();

            var tablasConsolidadoTask = ConsultarTablasDetalleLiquidacionAsync(consultaBase, cancellationToken);
            if (tSponsor is not null)
                await Task.WhenAll(tablasConsolidadoTask, tSponsor).ConfigureAwait(false);
            else
                await tablasConsolidadoTask.ConfigureAwait(false);

            string? nombreSponsor = null;
            byte[]? logoSponsor = null;
            if (tSponsor is not null)
                (nombreSponsor, logoSponsor) = await tSponsor.ConfigureAwait(false);

            var tablasConsolidado = await tablasConsolidadoTask.ConfigureAwait(false);

            if (!filtros.TodosPorHoja)
            {
                var totalRegistros = ContarRegistrosEnTablas(tablasConsolidado);
                await EscribirHojaDetalleLiquidacionAsync(request, titulo, consultaBase, tablasConsolidado, nombreSponsor, logoSponsor, cancellationToken).ConfigureAwait(false);
                RegistrarLogExportacion(totalRegistros);
                return (_excelBuilder.Build(), totalRegistros);
            }

            var totalAcumulado = ContarRegistrosEnTablas(tablasConsolidado);
            await EscribirHojaDetalleLiquidacionAsync(request, titulo, consultaBase, tablasConsolidado, nombreSponsor, logoSponsor, cancellationToken).ConfigureAwait(false);

            var nombresHojasUsados = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { NombreHojaConsolidado };
            foreach (var plan in filtros.PlanesPorHoja!)
            {
                var consultaPlan = ConstruirConsultaPorPlan(filtros, plan);
                var tablasPlan = await ConsultarTablasDetalleLiquidacionAsync(consultaPlan, cancellationToken).ConfigureAwait(false);
                totalAcumulado += ContarRegistrosEnTablas(tablasPlan);
                var nombreHoja = GenerarNombreHojaUnico(plan.NombrePlan, plan.PlanId, nombresHojasUsados);
                _excelBuilder.AgregarNuevaHoja(nombreHoja);
                await EscribirHojaDetalleLiquidacionAsync(request, titulo, consultaPlan, tablasPlan, nombreSponsor, logoSponsor, cancellationToken).ConfigureAwait(false);
            }

            RegistrarLogExportacion(totalAcumulado);
            return (_excelBuilder.Build(), totalAcumulado);
        }
        catch (Exception ex)
        {
            _logger.Error("Error al exportar detalle liquidación facturación", ex);
            throw new ErrorOperacionException("Error al exportar detalle liquidación facturación", ex);
        }
        finally
        {
            _excelBuilder.ConfigurarEstimacionAlturaFilasFiltrosCabecera(false);
            _excelBuilder.ConfigurarColumnaLogoIzquierdoCabecera(false);
            _excelBuilder.ConfigurarColumnaInicioContenidoExportacion(2);
        }
    }

    private void RegistrarLogExportacion(int totalRegistros) =>
        _logger.Info("Exportación detalle liquidación facturación completada",
            new Dictionary<string, string> { { "TotalRegistros", totalRegistros.ToString(CultureInfo.InvariantCulture) } });

    private static LiquidacionTotalesCabeceraConsultaRequest ConstruirConsultaPorPlan(
        FacturacionDetalleLiquidacionExportarFiltrosDto filtros,
        FacturacionDetalleLiquidacionPlanPorHojaDto plan) =>
        new(
            filtros.FechaHasta.Trim(),
            string.IsNullOrWhiteSpace(filtros.FechaDesde) ? null : filtros.FechaDesde.Trim(),
            [plan.ProductoId.ToString(CultureInfo.InvariantCulture)],
            [plan.PlanId.ToString(CultureInfo.InvariantCulture)],
            filtros.Sponsors,
            [plan.GrupoProductoId.ToString(CultureInfo.InvariantCulture)]);

    private static string GenerarNombreHojaUnico(string? nombrePlan, int planId, HashSet<string> nombresUsados)
    {
        var deseado = string.IsNullOrWhiteSpace(nombrePlan)
            ? $"Plan {planId}"
            : nombrePlan.Trim();
        var baseSanitizado = SanitizarNombreHojaExcel(deseado);
        var candidato = baseSanitizado;
        var indiceSufijo = 2;
        while (!nombresUsados.Add(candidato))
        {
            var sufijo = $" ({indiceSufijo})";
            var maxBase = Math.Max(1, 31 - sufijo.Length);
            var prefijo = baseSanitizado.Length <= maxBase ? baseSanitizado : baseSanitizado[..maxBase].TrimEnd();
            candidato = SanitizarNombreHojaExcel(prefijo + sufijo);
            indiceSufijo++;
        }

        return candidato;
    }

    private static string SanitizarNombreHojaExcel(string nombre)
    {
        var filtrado = string.Concat(nombre.Where(c => CaracteresInvalidosNombreHojaExcel.IndexOf(c, StringComparison.Ordinal) < 0 && !char.IsControl(c)));
        var s = filtrado.Trim();
        if (s.Length == 0)
            s = "Hoja";
        return s.Length <= 31 ? s : s[..31];
    }

    private async Task<TablasDetalleLiquidacionExport> ConsultarTablasDetalleLiquidacionAsync(
        LiquidacionTotalesCabeceraConsultaRequest consulta,
        CancellationToken cancellationToken)
    {
        var tCabecera = _facturacion.LiquidacionTotalesCabecera.Consultar.EjecutarAsync(consulta, null, null, cancellationToken);
        var tPrimer = _facturacion.PagosMensualesPrimerPagoDesglose.Consultar.EjecutarAsync(consulta, null, null, cancellationToken);
        var tSegundo = _facturacion.PagosMensualesSegundoPagoDesglose.Consultar.EjecutarAsync(consulta, null, null, cancellationToken);
        var tCobrosNr = _facturacion.CobrosNoRealizadosDesgloce.Consultar.EjecutarAsync(consulta, null, null, cancellationToken);
        var tSubDet = _facturacion.CabeceraSubDetalleDiario.Consultar.EjecutarAsync(consulta, null, null, cancellationToken);
        var tComp = _facturacion.TarifaPlanProductoComponentesPrimas.Consultar.EjecutarAsync(consulta, null, null, cancellationToken);

        await Task.WhenAll(tCabecera, tPrimer, tSegundo, tCobrosNr, tSubDet, tComp).ConfigureAwait(false);

        return new TablasDetalleLiquidacionExport(
            (await tCabecera.ConfigureAwait(false)).Datos,
            (await tPrimer.ConfigureAwait(false)).Datos,
            (await tSegundo.ConfigureAwait(false)).Datos,
            (await tCobrosNr.ConfigureAwait(false)).Datos,
            (await tSubDet.ConfigureAwait(false)).Datos,
            (await tComp.ConfigureAwait(false)).Datos);
    }

    private static int ContarRegistrosEnTablas(TablasDetalleLiquidacionExport t) =>
        t.DatosCabecera.Count + t.DatosPrimer.Count + t.DatosSegundo.Count + t.DatosCobrosNr.Count +
        t.DatosSubDet.Count + t.DatosComp.Count;

    /// <summary>
    /// Construye los textos de grupo, productos y plan para la cabecera del Excel: igual que otros reportes vía
    /// <see cref="ExportService"/> — prioridad a <c>filtrosNombres</c> en el JSON y, si no, resolución de IDs con Fabric.
    /// </summary>
    private async Task EscribirHojaDetalleLiquidacionAsync(
        ExportarReporteRequest request,
        string titulo,
        LiquidacionTotalesCabeceraConsultaRequest consulta,
        TablasDetalleLiquidacionExport tablas,
        string? nombreSponsor,
        byte[]? logoSponsor,
        CancellationToken cancellationToken)
    {
        _excelBuilder.AddHeader(titulo, ParsearFechaOpcional(consulta.FechaDesde), ParsearFechaOpcional(consulta.FechaHasta));
        if (logoSponsor is { Length: > 0 })
            _excelBuilder.AddLogo(logoSponsor);
        if (!string.IsNullOrWhiteSpace(nombreSponsor))
            _excelBuilder.AddSponsorNombre(nombreSponsor);

        var (textoGrupo, textoProductos, textoPlan, _) =
            await ObtenerTextosFiltrosCabeceraExcelAsync(request, consulta, nombreSponsor, cancellationToken).ConfigureAwait(false);

        _excelBuilder.SetFiltrosProductosYZonificacion(
            textoGrupo,
            textoProductos,
            textoPlan,
            null);

        var filaCuerpo = _excelBuilder.PrepararCabeceraEstandarSinTabla(FacturacionDetalleLiquidacionExcelBuilder.NumeroColumnasAnchoCabecera);
        var hoja = _excelBuilder.ObtenerHojaActivaParaContenidoAdicional();
        FacturacionDetalleLiquidacionExcelBuilder.EscribirCuerpoEnHoja(
            hoja,
            filaCuerpo,
            new FacturacionDetalleLiquidacionCuerpoHoja(
                new FacturacionDetalleLiquidacionTablasParaExcel(
                    tablas.DatosCabecera,
                    tablas.DatosPrimer,
                    tablas.DatosSegundo,
                    tablas.DatosCobrosNr,
                    tablas.DatosSubDet,
                    tablas.DatosComp),
                consulta.FechaDesde,
                consulta.FechaHasta),
            _excelBuilder.ObtenerColumnaInicioContenidoExportacion());

        _excelBuilder.RecalcularAlturaFilasFiltrosCabecera(FacturacionDetalleLiquidacionExcelBuilder.NumeroColumnasAnchoCabecera);
    }

    /// <summary>
    /// Obtiene textos legibles para la fila de filtros del Excel (alineado con <c>ExtraerFiltrosProductosYZonificacionAsync</c> en <see cref="ExportService"/>).
    /// </summary>
    private async Task<(string? Grupo, string? Productos, string? Plan, IReadOnlyList<(string Etiqueta, string Valor)> Zonificacion)> ObtenerTextosFiltrosCabeceraExcelAsync(
        ExportarReporteRequest request,
        LiquidacionTotalesCabeceraConsultaRequest consulta,
        string? nombreSponsorDesdeLogo,
        CancellationToken cancellationToken)
    {
        var (gFn, pFn, plFn, sponsorFn) = ExtraerTextosDesdeFiltrosNombresSiAplica(request.Filtros);

        string? grupo = gFn;
        string? productos = pFn;
        string? plan = plFn;

        if (grupo == null)
        {
            grupo = ListaAStringOTodos(consulta.GrupoProducto);
            if (!EsValorTodos(grupo))
                grupo = await _resolverNombresGruposProducto.ResolverNombresGruposProductoAsync(grupo, cancellationToken).ConfigureAwait(false) ?? grupo;
        }

        if (productos == null)
        {
            productos = ListaAStringOTodos(consulta.Productos);
            if (!EsValorTodos(productos))
                productos = await _resolverNombresProductos.ResolverNombresProductosAsync(productos, cancellationToken).ConfigureAwait(false) ?? productos;
        }

        if (plan == null)
        {
            plan = ListaAStringOTodos(consulta.Planes);
            if (!EsValorTodos(plan))
                plan = await _resolverNombresPlanes.ResolverNombresPlanesAsync(plan, cancellationToken).ConfigureAwait(false) ?? plan;
        }

        if (EsValorTodos(grupo))
        {
            productos = null;
            plan = null;
        }

        string textoSponsor;
        if (!string.IsNullOrWhiteSpace(sponsorFn))
            textoSponsor = sponsorFn;
        else if (consulta.Sponsors is { Count: 1 } && !string.IsNullOrWhiteSpace(nombreSponsorDesdeLogo))
            textoSponsor = nombreSponsorDesdeLogo;
        else
            textoSponsor = FormatearListaFiltro(consulta.Sponsors);

        var zonificacion = new List<(string Etiqueta, string Valor)> { ("Sponsor", textoSponsor) };
        return (grupo, productos, plan, zonificacion);
    }

    /// <summary>
    /// Lee grupo, productos, plan y sponsors desde <c>filtrosNombres</c> si el objeto existe (mismas claves que en exportaciones estándar).
    /// </summary>
    private static (string? Grupo, string? Productos, string? Plan, string? Sponsors) ExtraerTextosDesdeFiltrosNombresSiAplica(System.Text.Json.JsonElement filtros)
    {
        if (filtros.ValueKind != System.Text.Json.JsonValueKind.Object ||
            !filtros.TryGetProperty(ClaveFiltrosNombres, out var fn) ||
            fn.ValueKind != System.Text.Json.JsonValueKind.Object)
            return (null, null, null, null);

        return (
            BuscarPrimeraPropiedadConValor(fn, "grupoProducto", "GrupoProducto", "gruposProducto", "GruposProducto", "grupoProductos", "GrupoProductos"),
            BuscarPrimeraPropiedadConValor(fn, "productos", "Productos"),
            BuscarPrimeraPropiedadConValor(fn, "planes", "Planes", "plan", "Plan"),
            BuscarPrimeraPropiedadConValor(fn, "sponsors", "Sponsors", "sponsor", "Sponsor"));
    }

    private static string? BuscarPrimeraPropiedadConValor(System.Text.Json.JsonElement fn, params string[] nombresPropiedad)
    {
        foreach (var nombre in nombresPropiedad)
        {
            if (!fn.TryGetProperty(nombre, out var el) || el.ValueKind is System.Text.Json.JsonValueKind.Null)
                continue;
            var t = ElementoJsonATextoCabecera(el);
            if (!string.IsNullOrWhiteSpace(t))
                return t;
        }

        return null;
    }

    private static string? ElementoJsonATextoCabecera(System.Text.Json.JsonElement el) =>
        el.ValueKind switch
        {
            System.Text.Json.JsonValueKind.String => el.GetString(),
            System.Text.Json.JsonValueKind.Number => el.GetRawText(),
            System.Text.Json.JsonValueKind.Array => string.Join(
                ", ",
                el.EnumerateArray().Select(e => e.ValueKind switch
                {
                    System.Text.Json.JsonValueKind.Number => e.GetRawText(),
                    System.Text.Json.JsonValueKind.String => e.GetString() ?? string.Empty,
                    _ => e.GetRawText()
                }).Where(s => !string.IsNullOrWhiteSpace(s))),
            _ => null
        };

    private static string ListaAStringOTodos(List<string>? lista) =>
        lista == null || lista.Count == 0 ? ValorFiltroTodos : string.Join(", ", lista.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()));

    private static bool EsValorTodos(string? valor) =>
        !string.IsNullOrWhiteSpace(valor) && valor.Equals(ValorFiltroTodos, StringComparison.OrdinalIgnoreCase);

    private sealed record TablasDetalleLiquidacionExport(
        List<LiquidacionTotalesCabeceraItemDto> DatosCabecera,
        List<LiquidacionPagosMensualesPrimerPagoDesgloseItemDto> DatosPrimer,
        List<LiquidacionPagosMensualesSegundoPagoDesgloseItemDto> DatosSegundo,
        List<LiquidacionCobrosNoRealizadosDesgloceItemDto> DatosCobrosNr,
        List<LiquidacionCabeceraSubDetalleDiarioItemDto> DatosSubDet,
        List<TarifaPlanProductoComponentesPrimasItemDto> DatosComp);

    private static string FormatearListaFiltro(List<string>? lista) =>
        lista == null || lista.Count == 0 ? "Todos" : string.Join(", ", lista);

    private static DateTime? ParsearFechaOpcional(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return null;

        var t = texto.Trim();
        if (DateTime.TryParseExact(t, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
            return d;
        if (DateTime.TryParse(t, CultureInfo.GetCultureInfo("es-EC"), DateTimeStyles.None, out d))
            return d;
        return null;
    }

    /// <summary>
    /// Resuelve sponsor desde <c>sponsorId</c> del request o el primer elemento de <c>sponsors</c> en <c>filtros</c>.
    /// </summary>
    private static string? ExtraerSponsorIdDesdeRequestExportacion(ExportarReporteRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.SponsorId))
            return request.SponsorId;

        if (request.Filtros.ValueKind != JsonValueKind.Object)
            return null;

        if (request.Filtros.TryGetProperty("sponsors", out var arr) && arr.ValueKind == JsonValueKind.Array && arr.GetArrayLength() > 0)
        {
            var first = arr[0];
            return first.ValueKind == JsonValueKind.Number ? first.GetRawText() : first.GetString();
        }

        if (request.Filtros.TryGetProperty("sponsorId", out var sid))
        {
            var valor = sid.GetString();
            return string.IsNullOrWhiteSpace(valor) ? null : valor;
        }

        return null;
    }

    private static FacturacionDetalleLiquidacionExportarFiltrosDto DeserializarFiltros(ExportarReporteRequest request)
    {
        if (request.Filtros.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            return new FacturacionDetalleLiquidacionExportarFiltrosDto();

        try
        {
            return JsonSerializer.Deserialize<FacturacionDetalleLiquidacionExportarFiltrosDto>(
                       request.Filtros.GetRawText(),
                       OpcionesJsonFiltros)
                   ?? new FacturacionDetalleLiquidacionExportarFiltrosDto();
        }
        catch (JsonException ex)
        {
            throw new ArgumentException("Los filtros no tienen un formato JSON válido.", nameof(request), ex);
        }
    }
}
