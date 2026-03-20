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

    private static readonly JsonSerializerOptions OpcionesJsonFiltros = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly ReporteCasosDeUsoFacturacion _facturacion;
    private readonly ExcelReporteBuilder _excelBuilder;
    private readonly IObtenerDatosSponsorParaReporteServicio _obtenerDatosSponsor;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa el servicio con casos de uso de facturación, builder Excel, datos de sponsor y logger.
    /// </summary>
    public ExportarFacturacionDetalleLiquidacionServicio(
        ReporteCasosDeUsoAgrupados casosDeUsoAgrupados,
        ExcelReporteBuilder excelReporteBuilder,
        IObtenerDatosSponsorParaReporteServicio obtenerDatosSponsorParaReporteServicio,
        ILoggerPort logger)
    {
        _facturacion = casosDeUsoAgrupados?.Facturacion ?? throw new ArgumentNullException(nameof(casosDeUsoAgrupados));
        _excelBuilder = excelReporteBuilder ?? throw new ArgumentNullException(nameof(excelReporteBuilder));
        _obtenerDatosSponsor = obtenerDatosSponsorParaReporteServicio ?? throw new ArgumentNullException(nameof(obtenerDatosSponsorParaReporteServicio));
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

        var consulta = new LiquidacionTotalesCabeceraConsultaRequest(
            filtros.FechaHasta.Trim(),
            string.IsNullOrWhiteSpace(filtros.FechaDesde) ? null : filtros.FechaDesde.Trim(),
            filtros.Productos,
            filtros.Planes,
            filtros.Sponsors,
            filtros.GrupoProducto);

        try
        {
            var sponsorId = ExtraerSponsorIdDesdeRequestExportacion(request);
            Task<(string? NombreCompania, byte[]? LogoBytes)>? tSponsor = string.IsNullOrWhiteSpace(sponsorId)
                ? null
                : _obtenerDatosSponsor.ObtenerNombreYLogoAsync(sponsorId, cancellationToken);

            var tCabecera = _facturacion.LiquidacionTotalesCabecera.Consultar.EjecutarAsync(consulta, null, null, cancellationToken);
            var tPrimer = _facturacion.PagosMensualesPrimerPagoDesglose.Consultar.EjecutarAsync(consulta, null, null, cancellationToken);
            var tSegundo = _facturacion.PagosMensualesSegundoPagoDesglose.Consultar.EjecutarAsync(consulta, null, null, cancellationToken);
            var tCobrosNr = _facturacion.CobrosNoRealizadosDesgloce.Consultar.EjecutarAsync(consulta, null, null, cancellationToken);
            var tSubDet = _facturacion.CabeceraSubDetalleDiario.Consultar.EjecutarAsync(consulta, null, null, cancellationToken);
            var tComp = _facturacion.TarifaPlanProductoComponentesPrimas.Consultar.EjecutarAsync(consulta, null, null, cancellationToken);

            var tareasConsultaYSponsor = new List<Task>(7)
            {
                tCabecera,
                tPrimer,
                tSegundo,
                tCobrosNr,
                tSubDet,
                tComp
            };
            if (tSponsor != null)
                tareasConsultaYSponsor.Add(tSponsor);

            await Task.WhenAll(tareasConsultaYSponsor).ConfigureAwait(false);

            var datosCabecera = (await tCabecera.ConfigureAwait(false)).Datos;
            var datosPrimer = (await tPrimer.ConfigureAwait(false)).Datos;
            var datosSegundo = (await tSegundo.ConfigureAwait(false)).Datos;
            var datosCobrosNr = (await tCobrosNr.ConfigureAwait(false)).Datos;
            var datosSubDet = (await tSubDet.ConfigureAwait(false)).Datos;
            var datosComp = (await tComp.ConfigureAwait(false)).Datos;

            var totalRegistros = datosCabecera.Count + datosPrimer.Count + datosSegundo.Count + datosCobrosNr.Count +
                                 datosSubDet.Count + datosComp.Count;

            var titulo = string.IsNullOrWhiteSpace(request.NombreReporte)
                ? TituloReportePredeterminado
                : request.NombreReporte.Trim();

            string? nombreSponsor = null;
            byte[]? logoSponsor = null;
            if (tSponsor != null)
                (nombreSponsor, logoSponsor) = await tSponsor.ConfigureAwait(false);

            var fechaDesdeDt = ParsearFechaOpcional(consulta.FechaDesde);
            var fechaHastaDt = ParsearFechaOpcional(consulta.FechaHasta);

            _excelBuilder.AddHeader(titulo, fechaDesdeDt, fechaHastaDt);
            if (logoSponsor is { Length: > 0 })
                _excelBuilder.AddLogo(logoSponsor);
            if (!string.IsNullOrWhiteSpace(nombreSponsor))
                _excelBuilder.AddSponsorNombre(nombreSponsor);

            var filasZonificacion = new List<(string Etiqueta, string Valor)>
            {
                ("Sponsor", FormatearListaFiltro(consulta.Sponsors))
            };

            _excelBuilder.SetFiltrosProductosYZonificacion(
                FormatearListaFiltro(consulta.GrupoProducto),
                FormatearListaFiltro(consulta.Productos),
                FormatearListaFiltro(consulta.Planes),
                filasZonificacion);

            var filaCuerpo = _excelBuilder.PrepararCabeceraEstandarSinTabla(FacturacionDetalleLiquidacionExcelBuilder.NumeroColumnasAnchoCabecera);
            var hoja = _excelBuilder.ObtenerHojaActivaParaContenidoAdicional();
            FacturacionDetalleLiquidacionExcelBuilder.EscribirCuerpoEnHoja(
                hoja,
                filaCuerpo,
                new FacturacionDetalleLiquidacionCuerpoHoja(
                    new FacturacionDetalleLiquidacionTablasParaExcel(
                        datosCabecera,
                        datosPrimer,
                        datosSegundo,
                        datosCobrosNr,
                        datosSubDet,
                        datosComp),
                    consulta.FechaDesde,
                    consulta.FechaHasta));

            var bytes = _excelBuilder.Build();

            _logger.Info("Exportación detalle liquidación facturación completada",
                new Dictionary<string, string>
                {
                    { "TotalRegistros", totalRegistros.ToString() }
                });

            return (bytes, totalRegistros);
        }
        catch (Exception ex)
        {
            _logger.Error("Error al exportar detalle liquidación facturación", ex);
            throw new ErrorOperacionException("Error al exportar detalle liquidación facturación", ex);
        }
    }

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
