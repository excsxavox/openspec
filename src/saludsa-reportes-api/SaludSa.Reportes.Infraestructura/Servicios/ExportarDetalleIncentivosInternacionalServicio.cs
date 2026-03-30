using System.Text.Json;
using Grpc.Core;
using Microsoft.AspNetCore.Http;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.Puertos;
using Reportes.Infraestructura.Exportacion.Excel;
using Reportes.Infraestructura.Helpers;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.VentasIncentivosReporte;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Exporta el detalle internacional: primero el listado (<c>DetalleIncentivosInternacional</c>), luego una consulta por persona (<c>DetalleIncentivosInternacionalPorPersona</c>) reutilizando el mismo RPC de Ventas.
/// </summary>
public sealed class ExportarDetalleIncentivosInternacionalServicio : IExportarDetalleIncentivosInternacionalServicio
{
    private const string TituloReportePredeterminado = "DETALLE INCENTIVOS INTERNACIONAL";
    private const string CodigoIncentivoListado = "DetalleIncentivosInternacional";
    private const string CodigoIncentivoPorPersona = "DetalleIncentivosInternacionalPorPersona";
    private const string MensajeCompaniaIdRequerido = "En filtros debe enviarse 'companiaId' (o 'idCompania').";

    private readonly IVentasIncentivosReporteGrpcClient _ventasGrpc;
    private readonly ExcelReporteBuilder _excelBuilder;
    private readonly IObtenerDatosSponsorParaReporteServicio _obtenerDatosSponsor;
    private readonly IHttpContextAccessor? _httpContextAccessor;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa el servicio de exportación de detalle internacional.
    /// </summary>
    public ExportarDetalleIncentivosInternacionalServicio(
        IVentasIncentivosReporteGrpcClient ventasGrpc,
        ExcelReporteBuilder excelReporteBuilder,
        IObtenerDatosSponsorParaReporteServicio obtenerDatosSponsorParaReporte,
        ILoggerPort logger,
        IHttpContextAccessor? httpContextAccessor = null)
    {
        _ventasGrpc = ventasGrpc ?? throw new ArgumentNullException(nameof(ventasGrpc));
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
        var solicitudListado = VentasIncentivosExportacionSolicitudFabrica.CrearDesdeFiltros(filtros, CodigoIncentivoListado);
        solicitudListado.CodigoIncentivo = CodigoIncentivoListado;

        if (string.IsNullOrWhiteSpace(solicitudListado.CompaniaId))
            throw new ArgumentException(MensajeCompaniaIdRequerido, nameof(request));

        var metadata = CrearMetadataAuthorizationOpcional();
        var sponsorId = ExportarDetalleIncentivosInternacionalJsonHelper.ObtenerSponsorIdParaCabecera(request);
        var usarGerentesParaDetalle = VentasIncentivosExportacionSolicitudFabrica.DebeUsarGerentesParaDetallePorPersona(solicitudListado);

        var jsonListado = await ObtenerJsonListadoDesdeVentasAsync(solicitudListado, metadata, cancellationToken)
            .ConfigureAwait(false);

        using var documentoListado = JsonDocument.Parse(jsonListado);
        var elementosListado = ExportarDetalleIncentivosInternacionalJsonHelper.ExtraerElementosArregloDatos(documentoListado.RootElement);
        var totalRegistros = elementosListado.Count;

        var detallesJsonPorIndice = await ObtenerJsonDetallePorFilaEnParaleloAsync(
                elementosListado,
                solicitudListado,
                usarGerentesParaDetalle,
                metadata,
                cancellationToken)
            .ConfigureAwait(false);

        var documentosDetalle = new List<JsonDocument>();
        try
        {
            var detallesPorIndice = ExportarDetalleIncentivosInternacionalJsonHelper.MaterializarElementosDetalleDesdeTextoJson(
                detallesJsonPorIndice,
                documentosDetalle);
            var columnasGrupo = ExportarDetalleIncentivosInternacionalJsonHelper.ResolverYExpandirColumnasCatalogo(
                detallesPorIndice,
                usarGerentesParaDetalle);
            var filasExcel = ExportarDetalleIncentivosInternacionalJsonHelper.ConstruirFilasExcel(
                elementosListado,
                detallesPorIndice,
                columnasGrupo);

            return await GenerarLibroExcelDetalleInternacionalAsync(
                    new ParametrosCabeceraLibroExcelDetalleInternacional(
                        request,
                        filtros,
                        solicitudListado,
                        sponsorId),
                    new ParametrosTablaLibroExcelDetalleInternacional(
                        elementosListado,
                        columnasGrupo,
                        filasExcel,
                        totalRegistros),
                    cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            foreach (var doc in documentosDetalle)
                doc.Dispose();
        }
    }

    /// <summary>
    /// Invoca Ventas para el listado y devuelve el JSON crudo; encapsula el error de cliente gRPC no configurado.
    /// </summary>
    private async Task<string> ObtenerJsonListadoDesdeVentasAsync(
        ConsultarResumenInternacionalExportacionSolicitud solicitudListado,
        Metadata? metadata,
        CancellationToken cancellationToken)
    {
        try
        {
            var respuestaListado = await _ventasGrpc
                .ConsultarResumenInternacionalParaExportacionAsync(solicitudListado, metadata, cancellationToken)
                .ConfigureAwait(false);
            return string.IsNullOrWhiteSpace(respuestaListado.DatosJson) ? "[]" : respuestaListado.DatosJson;
        }
        catch (NotSupportedException ex)
        {
            throw CrearErrorOperacionClienteGrpcNoDisponible(ex);
        }
    }

    /// <summary>
    /// Por cada fila del listado consulta el detalle por persona y guarda el texto JSON del primer elemento (sin retener <see cref="JsonElement"/> ligados a documentos dispuestos).
    /// </summary>
    private async Task<string?[]> ObtenerJsonDetallePorFilaEnParaleloAsync(
        List<JsonElement> elementosListado,
        ConsultarResumenInternacionalExportacionSolicitud solicitudListado,
        bool usarGerentesParaDetalle,
        Metadata? metadata,
        CancellationToken cancellationToken)
    {
        var totalRegistros = elementosListado.Count;
        var salida = new string?[totalRegistros];
        if (totalRegistros == 0)
            return salida;

        try
        {
            await Parallel.ForEachAsync(
                    Enumerable.Range(0, totalRegistros),
                    new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = cancellationToken },
                    async (indice, ct) =>
                    {
                        var idPersona = ExportarDetalleIncentivosInternacionalJsonHelper.ObtenerIdPersonaListado(elementosListado[indice]);
                        if (string.IsNullOrWhiteSpace(idPersona))
                            return;

                        var solicitudDetalle = VentasIncentivosExportacionSolicitudFabrica.ClonarBaseSinPersonas(solicitudListado);
                        solicitudDetalle.CodigoIncentivo = CodigoIncentivoPorPersona;
                        if (usarGerentesParaDetalle)
                            solicitudDetalle.Gerentes.Add(idPersona);
                        else
                            solicitudDetalle.Vendedores.Add(idPersona);

                        var respuestaDetalle = await _ventasGrpc
                            .ConsultarResumenInternacionalParaExportacionAsync(solicitudDetalle, metadata, ct)
                            .ConfigureAwait(false);
                        var jsonDetalle = string.IsNullOrWhiteSpace(respuestaDetalle.DatosJson)
                            ? "[]"
                            : respuestaDetalle.DatosJson;

                        using var docDetalle = JsonDocument.Parse(jsonDetalle);
                        var items = ExportarDetalleIncentivosInternacionalJsonHelper.ExtraerElementosArregloDatos(docDetalle.RootElement);
                        if (items.Count > 0)
                            salida[indice] = items[0].GetRawText();
                    })
                .ConfigureAwait(false);
        }
        catch (NotSupportedException ex)
        {
            throw CrearErrorOperacionClienteGrpcNoDisponible(ex);
        }

        return salida;
    }

    /// <summary>
    /// Arma cabecera, filtros y tabla en el builder de Excel; un solo bloque try/catch para errores de generación.
    /// </summary>
    private async Task<(byte[] ArchivoBytes, int TotalRegistros)> GenerarLibroExcelDetalleInternacionalAsync(
        ParametrosCabeceraLibroExcelDetalleInternacional cabecera,
        ParametrosTablaLibroExcelDetalleInternacional tabla,
        CancellationToken cancellationToken)
    {
        var fechaInicio = ExportarDetalleIncentivosInternacionalJsonHelper.ParsearFechaDesdeFiltros(cabecera.Filtros, "fechaInicio", "fechaInicioIso");
        var fechaFin = ExportarDetalleIncentivosInternacionalJsonHelper.ParsearFechaDesdeFiltros(cabecera.Filtros, "fechaFin", "fechaFinIso");

        var (nombreSponsor, logoSponsor) = await ObtenerNombreYLogoSponsorSiAplicaAsync(cabecera.SponsorId, cancellationToken)
            .ConfigureAwait(false);

        var nombreColumnas = DetalleIncentivosInternacionalExcelBuilder.CalcularNumeroColumnasAnchoCabecera(tabla.ColumnasGrupo.Count);
        string? textoVendedoresParaCabecera = null;
        if (cabecera.SolicitudListado.Vendedores.Count > 0)
            textoVendedoresParaCabecera = ExportarDetalleIncentivosInternacionalJsonHelper.ResolverNombresPersonasParaCabecera(
                tabla.ElementosListado,
                cabecera.SolicitudListado.Vendedores);

        try
        {
            return EscribirLibroExcelDetalleInternacional(
                cabecera,
                tabla,
                new ContextoCabeceraLibroExcelDetalleInternacional(
                    fechaInicio,
                    fechaFin,
                    logoSponsor,
                    nombreSponsor,
                    nombreColumnas,
                    textoVendedoresParaCabecera));
        }
        catch (Exception ex) when (ex is not ArgumentException and not ErrorOperacionException)
        {
            _logger.Error("Error al generar Excel de detalle incentivos internacional", ex);
            throw new ErrorOperacionException("Error al generar el Excel de detalle de incentivos internacional.", ex);
        }
        finally
        {
            RestaurarConfiguracionExcelBuilderTrasExportacion();
        }
    }

    private async Task<(string? NombreSponsor, byte[]? LogoBytes)> ObtenerNombreYLogoSponsorSiAplicaAsync(
        string? sponsorId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(sponsorId))
            return (null, null);

        return await _obtenerDatosSponsor.ObtenerNombreYLogoAsync(sponsorId, cancellationToken).ConfigureAwait(false);
    }

    private (byte[] ArchivoBytes, int TotalRegistros) EscribirLibroExcelDetalleInternacional(
        ParametrosCabeceraLibroExcelDetalleInternacional cabecera,
        ParametrosTablaLibroExcelDetalleInternacional tabla,
        ContextoCabeceraLibroExcelDetalleInternacional contextoCabecera)
    {
        AplicarConfiguracionExcelParaDetalleInternacional();

        var titulo = string.IsNullOrWhiteSpace(cabecera.Request.NombreReporte)
            ? TituloReportePredeterminado
            : cabecera.Request.NombreReporte.Trim();

        _excelBuilder.AddHeader(titulo, contextoCabecera.FechaInicio, contextoCabecera.FechaFin);
        if (contextoCabecera.LogoSponsor is { Length: > 0 })
            _excelBuilder.AddLogo(contextoCabecera.LogoSponsor);
        if (!string.IsNullOrWhiteSpace(contextoCabecera.NombreSponsor))
            _excelBuilder.AddSponsorNombre(contextoCabecera.NombreSponsor);

        var filtrosCabecera = ExportarDetalleIncentivosInternacionalJsonHelper.ConstruirListaFiltrosCabecera(
            cabecera.SolicitudListado,
            contextoCabecera.FechaInicio,
            contextoCabecera.FechaFin,
            contextoCabecera.TextoVendedoresParaCabecera);
        _excelBuilder.SetFiltrosProductosYZonificacion(null, null, null, filtrosCabecera);

        var filaCuerpo = _excelBuilder.PrepararCabeceraEstandarSinTabla(contextoCabecera.NumeroColumnasAnchoCabecera);
        var hoja = _excelBuilder.ObtenerHojaActivaParaContenidoAdicional();
        var colInicio = _excelBuilder.ObtenerColumnaInicioContenidoExportacion();

        DetalleIncentivosInternacionalExcelBuilder.EscribirTabla(
            hoja,
            filaCuerpo,
            colInicio,
            tabla.ColumnasGrupo,
            tabla.FilasExcel);

        _excelBuilder.RecalcularAlturaFilasFiltrosCabecera(contextoCabecera.NumeroColumnasAnchoCabecera);
        return (_excelBuilder.Build(), tabla.TotalRegistros);
    }

    private void AplicarConfiguracionExcelParaDetalleInternacional()
    {
        _excelBuilder.ConfigurarColumnaInicioContenidoExportacion(3);
        _excelBuilder.ConfigurarColumnaLogoIzquierdoCabecera(true);
        _excelBuilder.ConfigurarLogosInsetUnaColumnaRecuadro(true);
    }

    private void RestaurarConfiguracionExcelBuilderTrasExportacion()
    {
        _excelBuilder.ConfigurarLogosInsetUnaColumnaRecuadro(false);
        _excelBuilder.ConfigurarColumnaLogoIzquierdoCabecera(false);
        _excelBuilder.ConfigurarColumnaInicioContenidoExportacion(2);
    }

    private ErrorOperacionException CrearErrorOperacionClienteGrpcNoDisponible(NotSupportedException ex)
    {
        _logger.Error("Exportación detalle incentivos internacional: cliente gRPC no configurado", ex);
        return new ErrorOperacionException(ex.Message, ex);
    }

    private Metadata? CrearMetadataAuthorizationOpcional()
    {
        var auth = _httpContextAccessor?.HttpContext?.Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(auth))
            return null;
        return new Metadata { { "Authorization", auth } };
    }

    /// <summary>
    /// Valores ya resueltos para pintar cabecera, filtros y anchos del Excel de detalle internacional.
    /// </summary>
    private sealed record ContextoCabeceraLibroExcelDetalleInternacional(
        DateTime? FechaInicio,
        DateTime? FechaFin,
        byte[]? LogoSponsor,
        string? NombreSponsor,
        int NumeroColumnasAnchoCabecera,
        string? TextoVendedoresParaCabecera);
}
