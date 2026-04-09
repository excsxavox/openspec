using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using Grpc.Core;
using Microsoft.AspNetCore.Http;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.Puertos;
using Reportes.Infraestructura.Exportacion.Excel;
using Reportes.Infraestructura.Helpers;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.VentasIncentivosPuntos;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Obtiene el JSON completo vía gRPC Ventas (incentivos por puntos) y arma el Excel con pivot por vendedor y mes.
/// </summary>
public sealed class ExportarResumenIncentivosPuntosServicio : IExportarResumenIncentivosPuntosServicio
{
    private const string TituloReportePredeterminado = "RESUMEN INCENTIVOS POR PUNTOS";
    private const string CodigoIncentivoPredeterminado = "ResumenIncentivosPuntos";
    private const string MensajeCompaniaIdRequerido = "En filtros debe enviarse 'companiaId' (o 'idCompania').";

    private readonly IVentasIncentivosPuntosGrpcClient _ventasIncentivosPuntosGrpc;
    private readonly ExcelReporteBuilder _excelBuilder;
    private readonly IObtenerDatosSponsorParaReporteServicio _obtenerDatosSponsor;
    private readonly IHttpContextAccessor? _httpContextAccessor;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa el servicio de exportación.
    /// </summary>
    public ExportarResumenIncentivosPuntosServicio(
        IVentasIncentivosPuntosGrpcClient ventasIncentivosPuntosGrpc,
        ExcelReporteBuilder excelReporteBuilder,
        IObtenerDatosSponsorParaReporteServicio obtenerDatosSponsorParaReporte,
        ILoggerPort logger,
        IHttpContextAccessor? httpContextAccessor = null)
    {
        _ventasIncentivosPuntosGrpc = ventasIncentivosPuntosGrpc
            ?? throw new ArgumentNullException(nameof(ventasIncentivosPuntosGrpc));
        _excelBuilder = excelReporteBuilder ?? throw new ArgumentNullException(nameof(excelReporteBuilder));
        _obtenerDatosSponsor = obtenerDatosSponsorParaReporte
            ?? throw new ArgumentNullException(nameof(obtenerDatosSponsorParaReporte));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _httpContextAccessor = httpContextAccessor;
    }

    /// <inheritdoc />
    public async Task<(byte[] ArchivoBytes, int TotalRegistros)> ExportarAsync(
        ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        var filtros = request.Filtros;
        var solicitudCabecera = VentasIncentivosExportacionSolicitudFabrica.CrearDesdeFiltros(
            filtros,
            CodigoIncentivoPredeterminado);
        if (string.IsNullOrWhiteSpace(solicitudCabecera.CompaniaId))
            throw new ArgumentException(MensajeCompaniaIdRequerido, nameof(request));

        var solicitudJson = VentasIncentivosExportacionSolicitudFabrica.CrearSolicitudIncentivosPuntosJsonDesdeFiltros(filtros);
        var solicitudGrpc = new IncentivosPuntosExportacionSolicitud { SolicitudJson = solicitudJson };

        var metadata = CrearMetadataAuthorizationOpcional();
        var sponsorId = ExportarDetalleIncentivosPuntosJsonHelper.ObtenerSponsorIdParaCabecera(request);
        var ventasTask = _ventasIncentivosPuntosGrpc.ConsultarResumenPorMesParaExportacionAsync(
            solicitudGrpc,
            metadata,
            cancellationToken);
        Task<(string? NombreCompania, byte[]? LogoBytes)>? sponsorTask = string.IsNullOrWhiteSpace(sponsorId)
            ? null
            : _obtenerDatosSponsor.ObtenerNombreYLogoAsync(sponsorId, cancellationToken);

        IncentivosPuntosExportacionRespuesta respuesta;
        string? nombreSponsor = null;
        byte[]? logoSponsor = null;
        try
        {
            if (sponsorTask is not null)
                await Task.WhenAll(ventasTask, sponsorTask).ConfigureAwait(false);
            else
                await ventasTask.ConfigureAwait(false);

            respuesta = await ventasTask.ConfigureAwait(false);
            if (sponsorTask is not null)
                (nombreSponsor, logoSponsor) = await sponsorTask.ConfigureAwait(false);
        }
        catch (NotSupportedException ex)
        {
            _logger.Error("Exportación resumen incentivos por puntos: cliente gRPC no configurado", ex);
            throw new ErrorOperacionException(ex.Message, ex);
        }
        catch (Exception ex)
        {
            _logger.Error("Exportación resumen incentivos por puntos: error en Ventas gRPC o sponsor (antes de Excel)", ex);
            throw;
        }

        var fechaInicio = ExportarDetalleIncentivosPuntosJsonHelper.ParsearFechaDesdeFiltros(
            filtros,
            "fechaInicio",
            "fechaInicioIso",
            "fecha_inicio",
            "fecha_inicio_iso");
        var fechaFin = ExportarDetalleIncentivosPuntosJsonHelper.ParsearFechaDesdeFiltros(
            filtros,
            "fechaFin",
            "fechaFinIso",
            "fecha_fin",
            "fecha_fin_iso");

        var datosJson = string.IsNullOrWhiteSpace(respuesta.DatosJson) ? "[]" : respuesta.DatosJson;
        List<(int Anio, int Mes)> meses;
        List<FilaPivotResumenIncentivosPuntos> filasPivot;
        int totalFilas;
        string? textoVendedoresParaCabecera = null;
        JsonDocument jsonDoc;
        try
        {
            jsonDoc = JsonDocument.Parse(datosJson);
        }
        catch (JsonException ex)
        {
            _logger.Error("Exportación resumen incentivos por puntos: datos_json de Ventas no es JSON válido", ex);
            throw new ArgumentException("La respuesta de Ventas (datos_json) no es JSON válido para el resumen por mes.", ex);
        }

        using (jsonDoc)
        {
            var elementosJson = ResumenIncentivosPuntosPivotJson.ExtraerElementosArregloDatos(jsonDoc.RootElement);
            totalFilas = elementosJson.Count;
            _logger.Info(
                "Exportación resumen incentivos por puntos: datos recibidos de Ventas (gRPC)",
                new Dictionary<string, string>
                {
                    ["filasEnJson"] = totalFilas.ToString(CultureInfo.InvariantCulture),
                    ["longitudDatosJson"] = datosJson.Length.ToString(CultureInfo.InvariantCulture)
                });
            meses = ResumenIncentivosPuntosPivotJson.CalcularMesesParaColumnas(elementosJson, fechaInicio, fechaFin);
            filasPivot = ResumenIncentivosPuntosPivotJson.ConstruirFilasPivot(elementosJson, meses);
            if (solicitudCabecera.Vendedores.Count > 0)
            {
                textoVendedoresParaCabecera = ExportarDetalleIncentivosPuntosJsonHelper.ResolverNombresPersonasParaCabecera(
                    elementosJson,
                    solicitudCabecera.Vendedores);
            }
        }

        var nombreColumnas = ResumenIncentivosPuntosExcelBuilder.CalcularNumeroColumnasAnchoCabecera(meses.Count);

        try
        {
            _excelBuilder.ConfigurarColumnaInicioContenidoExportacion(3);
            _excelBuilder.ConfigurarColumnaLogoIzquierdoCabecera(true);
            _excelBuilder.ConfigurarLogosInsetUnaColumnaRecuadro(true);

            var titulo = string.IsNullOrWhiteSpace(request.NombreReporte)
                ? TituloReportePredeterminado
                : request.NombreReporte.Trim();

            _excelBuilder.AddHeader(titulo, fechaInicio, fechaFin);
            if (logoSponsor is { Length: > 0 })
                _excelBuilder.AddLogo(logoSponsor);
            if (!string.IsNullOrWhiteSpace(nombreSponsor))
                _excelBuilder.AddSponsorNombre(nombreSponsor);

            var filtrosZonificacion = ExportarDetalleIncentivosPuntosJsonHelper.ConstruirListaFiltrosCabecera(
                solicitudCabecera,
                fechaInicio,
                fechaFin,
                textoVendedoresParaCabecera);
            _excelBuilder.SetFiltrosProductosYZonificacion(null, null, null, filtrosZonificacion);

            var filaCuerpo = _excelBuilder.PrepararCabeceraEstandarSinTabla(nombreColumnas);
            var hoja = _excelBuilder.ObtenerHojaActivaParaContenidoAdicional();
            var colInicio = _excelBuilder.ObtenerColumnaInicioContenidoExportacion();

            ResumenIncentivosPuntosExcelBuilder.EscribirTablaPivot(
                hoja,
                filaCuerpo,
                colInicio,
                meses,
                filasPivot);

            _excelBuilder.RecalcularAlturaFilasFiltrosCabecera(nombreColumnas);
            return (_excelBuilder.Build(), totalFilas);
        }
        catch (Exception ex) when (ex is not ArgumentException and not ErrorOperacionException)
        {
            _logger.Error("Error al generar Excel de resumen incentivos por puntos", ex);
            throw new ErrorOperacionException("Error al generar el Excel de resumen de incentivos por puntos.", ex);
        }
        finally
        {
            _excelBuilder.ConfigurarLogosInsetUnaColumnaRecuadro(false);
            _excelBuilder.ConfigurarColumnaLogoIzquierdoCabecera(false);
            _excelBuilder.ConfigurarColumnaInicioContenidoExportacion(2);
        }
    }

    private Metadata? CrearMetadataAuthorizationOpcional()
    {
        var auth = _httpContextAccessor?.HttpContext?.Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(auth))
            return null;
        var m = new Metadata { { "Authorization", auth } };
        return m;
    }
}
