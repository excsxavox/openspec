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
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Incentivos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Incentivos;
using SaludSa.Compartido.Grpc.VentasIncentivosPuntos;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Obtiene el JSON completo vía gRPC Ventas (incentivos por puntos) y arma el Excel con pivot por vendedor y mes.
/// </summary>
public sealed class ExportarResumenIncentivosPuntosServicio : IExportarResumenIncentivosPuntosServicio
{
    private const string TituloReportePredeterminado = "Resumen de Incentivos";
    private const string CodigoIncentivoPredeterminado = "ResumenIncentivosPuntos";
    private const string MensajeCompaniaIdRequerido = "En filtros debe enviarse 'companiaId' (o 'idCompania').";

    private readonly IVentasIncentivosPuntosGrpcClient _ventasIncentivosPuntosGrpc;
    private readonly ExcelReporteBuilder _excelBuilder;
    private readonly IObtenerDatosSponsorParaReporteServicio _obtenerDatosSponsor;
    private readonly IResolverTextoPerfilFiltrosCabeceraIncentivosServicio _resolverTextoPerfilCabecera;
    private readonly IUsuariosGrpcClient _usuariosGrpc;
    private readonly IHttpContextAccessor? _httpContextAccessor;
    private readonly ILoggerPort _logger;

    private sealed record ContextoPivotResumenIncentivos(
        List<(int Anio, int Mes)> Meses,
        List<FilaPivotResumenIncentivosPuntos> FilasPivot,
        int TotalFilas,
        string? TextoVendedoresParaCabecera);

    /// <summary>
    /// Fechas de informe, datos de sponsor y texto de perfil para la cabecera del Excel (reduce aridad del generador).
    /// </summary>
    private sealed record CabeceraExcelResumenIncentivos(
        DateTime? FechaInicio,
        DateTime? FechaFin,
        string? NombreSponsor,
        byte[]? LogoSponsor,
        string? TextoPerfilResueltoParaCabecera,
        string? TextoLugaresResueltoParaCabecera);

    /// <summary>
    /// Inicializa el servicio de exportación.
    /// </summary>
    /// <param name="usuariosGrpc">Cliente gRPC de Usuarios (nombres de lugar en cabecera del Excel).</param>
    public ExportarResumenIncentivosPuntosServicio(
        IVentasIncentivosPuntosGrpcClient ventasIncentivosPuntosGrpc,
        ExcelReporteBuilder excelReporteBuilder,
        IObtenerDatosSponsorParaReporteServicio obtenerDatosSponsorParaReporte,
        IResolverTextoPerfilFiltrosCabeceraIncentivosServicio resolverTextoPerfilCabecera,
        IUsuariosGrpcClient usuariosGrpc,
        ILoggerPort logger,
        IHttpContextAccessor? httpContextAccessor = null)
    {
        _ventasIncentivosPuntosGrpc = ventasIncentivosPuntosGrpc
            ?? throw new ArgumentNullException(nameof(ventasIncentivosPuntosGrpc));
        _excelBuilder = excelReporteBuilder ?? throw new ArgumentNullException(nameof(excelReporteBuilder));
        _obtenerDatosSponsor = obtenerDatosSponsorParaReporte
            ?? throw new ArgumentNullException(nameof(obtenerDatosSponsorParaReporte));
        _resolverTextoPerfilCabecera = resolverTextoPerfilCabecera
            ?? throw new ArgumentNullException(nameof(resolverTextoPerfilCabecera));
        _usuariosGrpc = usuariosGrpc ?? throw new ArgumentNullException(nameof(usuariosGrpc));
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

        var perfilesEfectivos = ExportarReportePerfilesIncentivosResolver.ObtenerPerfilesEfectivos(request);
        IncentivosExportacionPerfilesValidador.AsegurarValidosOThrow(perfilesEfectivos);

        var solicitudJson = VentasIncentivosExportacionSolicitudFabrica.CrearSolicitudIncentivosPuntosJsonDesdeFiltros(filtros);
        var solicitudGrpc = new IncentivosPuntosExportacionSolicitud { SolicitudJson = solicitudJson };
        IncentivosExportacionPerfilesGrpcMapeador.AsignarAPuntos(perfilesEfectivos!, solicitudGrpc);
        var metadata = CrearMetadataAuthorizationOpcional();
        var sponsorId = ExportarDetalleIncentivosPuntosJsonHelper.ObtenerSponsorIdParaCabecera(request);

        var (respuesta, nombreSponsor, logoSponsor) = await ObtenerRespuestaVentasYSponsorAsync(
            solicitudGrpc,
            sponsorId,
            metadata,
            cancellationToken).ConfigureAwait(false);

        var (fechaInicio, fechaFin) = ObtenerRangoFechasInforme(filtros);
        var contextoPivot = ConstruirContextoPivotDesdeDatosJson(
            respuesta.DatosJson,
            fechaInicio,
            fechaFin,
            solicitudCabecera);

        string? textoPerfilCabecera = null;
        if (!string.IsNullOrWhiteSpace(solicitudCabecera.CodigoPerfil))
        {
            textoPerfilCabecera = await _resolverTextoPerfilCabecera
                .ResolverTextoParaCabeceraAsync(solicitudCabecera.CodigoPerfil, cancellationToken)
                .ConfigureAwait(false);
        }

        string? textoLugaresCabecera = null;
        if (solicitudCabecera.IdLugar.Count > 0)
        {
            textoLugaresCabecera = await IncentivosPuntosCabeceraLugaresResolver
                .ResolverTextoLugaresParaCabeceraAsync(_usuariosGrpc, solicitudCabecera.IdLugar, _logger, cancellationToken)
                .ConfigureAwait(false);
        }

        return GenerarLibroExcelResumenPuntos(
            request,
            solicitudCabecera,
            contextoPivot,
            new CabeceraExcelResumenIncentivos(
                fechaInicio,
                fechaFin,
                nombreSponsor,
                logoSponsor,
                textoPerfilCabecera,
                textoLugaresCabecera));
    }

    /// <summary>
    /// Espera la respuesta gRPC de Ventas y, si aplica, nombre y logo del sponsor.
    /// </summary>
    private async Task<(
        IncentivosPuntosExportacionRespuesta Respuesta,
        string? NombreSponsor,
        byte[]? LogoSponsor)> ObtenerRespuestaVentasYSponsorAsync(
        IncentivosPuntosExportacionSolicitud solicitudGrpc,
        string? sponsorId,
        Metadata? metadata,
        CancellationToken cancellationToken)
    {
        var ventasTask = _ventasIncentivosPuntosGrpc.ConsultarResumenPorMesParaExportacionAsync(
            solicitudGrpc,
            metadata,
            cancellationToken);
        Task<(string? NombreCompania, byte[]? LogoBytes)>? sponsorTask = string.IsNullOrWhiteSpace(sponsorId)
            ? null
            : _obtenerDatosSponsor.ObtenerNombreYLogoAsync(sponsorId, cancellationToken);

        try
        {
            if (sponsorTask is not null)
                await Task.WhenAll(ventasTask, sponsorTask).ConfigureAwait(false);
            else
                await ventasTask.ConfigureAwait(false);

            var respuesta = await ventasTask.ConfigureAwait(false);
            if (sponsorTask is null)
                return (respuesta, null, null);

            var (nombreSponsor, logoSponsor) = await sponsorTask.ConfigureAwait(false);
            return (respuesta, nombreSponsor, logoSponsor);
        }
        catch (NotSupportedException ex)
        {
            _logger.Error("Exportación resumen incentivos por puntos: cliente gRPC no configurado", ex);
            throw new ErrorOperacionException(ex.Message, ex);
        }
        catch (Exception ex)
        {
            _logger.Error("Exportación resumen incentivos por puntos: error en Ventas gRPC o sponsor (antes de Excel)", ex);
            throw new ErrorOperacionException(ex.Message, ex);
        }
    }

    /// <summary>
    /// Lee fechas de informe desde el objeto JSON de filtros.
    /// </summary>
    private static (DateTime? FechaInicio, DateTime? FechaFin) ObtenerRangoFechasInforme(JsonElement filtros)
    {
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
        return (fechaInicio, fechaFin);
    }

    /// <summary>
    /// Parsea <c>datos_json</c> de Ventas y construye meses, filas pivot y texto de vendedores para cabecera.
    /// </summary>
    private ContextoPivotResumenIncentivos ConstruirContextoPivotDesdeDatosJson(
        string? datosJsonRaw,
        DateTime? fechaInicio,
        DateTime? fechaFin,
        IncentivosPuntosExportacionCabeceraSolicitud solicitudCabecera)
    {
        var datosJson = string.IsNullOrWhiteSpace(datosJsonRaw) ? "[]" : datosJsonRaw;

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
            var totalFilas = elementosJson.Count;
            _logger.Info(
                "Exportación resumen incentivos por puntos: datos recibidos de Ventas (gRPC)",
                new Dictionary<string, string>
                {
                    ["filasEnJson"] = totalFilas.ToString(CultureInfo.InvariantCulture),
                    ["longitudDatosJson"] = datosJson.Length.ToString(CultureInfo.InvariantCulture)
                });

            var meses = ResumenIncentivosPuntosPivotJson.CalcularMesesParaColumnas(elementosJson, fechaInicio, fechaFin);
            var filasPivot = ResumenIncentivosPuntosPivotJson.ConstruirFilasPivot(elementosJson, meses);

            string? textoVendedoresParaCabecera = null;
            if (solicitudCabecera.Vendedores.Count > 0)
            {
                textoVendedoresParaCabecera = ExportarDetalleIncentivosPuntosJsonHelper.ResolverNombresPersonasParaCabecera(
                    elementosJson,
                    solicitudCabecera.Vendedores);
            }

            return new ContextoPivotResumenIncentivos(meses, filasPivot, totalFilas, textoVendedoresParaCabecera);
        }
    }

    /// <summary>
    /// Arma cabecera, tabla pivot y bytes del libro Excel; restaura configuración del builder en <c>finally</c>.
    /// </summary>
    private (byte[] ArchivoBytes, int TotalRegistros) GenerarLibroExcelResumenPuntos(
        ExportarReporteRequest request,
        IncentivosPuntosExportacionCabeceraSolicitud solicitudCabecera,
        ContextoPivotResumenIncentivos contextoPivot,
        CabeceraExcelResumenIncentivos cabecera)
    {
        var nombreColumnas = ResumenIncentivosPuntosExcelBuilder.CalcularNumeroColumnasAnchoCabecera(contextoPivot.Meses.Count);

        try
        {
            _excelBuilder.ConfigurarColumnaInicioContenidoExportacion(3);
            _excelBuilder.ConfigurarColumnaLogoIzquierdoCabecera(true);
            _excelBuilder.ConfigurarLogosInsetUnaColumnaRecuadro(true);

            var titulo = ExportarDetalleIncentivosPuntosJsonHelper.ResolverTituloReporteExcelIncentivosPuntos(
                request.NombreReporte,
                TituloReportePredeterminado);

            _excelBuilder.AddHeader(titulo, cabecera.FechaInicio, cabecera.FechaFin);
            if (cabecera.LogoSponsor is { Length: > 0 })
                _excelBuilder.AddLogo(cabecera.LogoSponsor);
            if (!string.IsNullOrWhiteSpace(cabecera.NombreSponsor))
                _excelBuilder.AddSponsorNombre(cabecera.NombreSponsor);

            var filtrosZonificacion = ExportarDetalleIncentivosPuntosJsonHelper.ConstruirListaFiltrosCabecera(
                solicitudCabecera,
                cabecera.TextoPerfilResueltoParaCabecera,
                contextoPivot.TextoVendedoresParaCabecera,
                cabecera.TextoLugaresResueltoParaCabecera);
            _excelBuilder.SetFiltrosProductosYZonificacion(null, null, null, filtrosZonificacion);

            var filaCuerpo = _excelBuilder.PrepararCabeceraEstandarSinTabla(nombreColumnas);
            var hoja = _excelBuilder.ObtenerHojaActivaParaContenidoAdicional();
            var colInicio = _excelBuilder.ObtenerColumnaInicioContenidoExportacion();

            ResumenIncentivosPuntosExcelBuilder.EscribirTablaPivot(
                hoja,
                filaCuerpo,
                colInicio,
                contextoPivot.Meses,
                contextoPivot.FilasPivot);

            _excelBuilder.RecalcularAlturaFilasFiltrosCabecera(nombreColumnas);
            return (_excelBuilder.Build(), contextoPivot.TotalFilas);
        }
        catch (ArgumentException)
        {
            throw;
        }
        catch (ErrorOperacionException)
        {
            throw;
        }
        catch (Exception ex)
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
