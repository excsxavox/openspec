using System.Diagnostics;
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
/// Exporta el detalle de incentivos por puntos vía gRPC <c>VentasIncentivosPuntos</c> (listado y detalle por persona), misma carga que las APIs HTTP.
/// </summary>
public sealed class ExportarDetalleIncentivosPuntosServicio : IExportarDetalleIncentivosPuntosServicio
{
    private const string TituloReportePredeterminado = "DETALLE INCENTIVOS POR PUNTOS";
    private const string MensajeCompaniaIdRequerido = "En filtros debe enviarse 'companiaId' (o 'idCompania').";

    private readonly IVentasIncentivosPuntosGrpcClient _ventasIncentivosPuntosGrpc;
    private readonly ExcelReporteBuilder _excelBuilder;
    private readonly IObtenerDatosSponsorParaReporteServicio _obtenerDatosSponsor;
    private readonly IHttpContextAccessor? _httpContextAccessor;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa el servicio de exportación de detalle por puntos.
    /// </summary>
    public ExportarDetalleIncentivosPuntosServicio(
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
        var solicitudListado = VentasIncentivosExportacionSolicitudFabrica.CrearDesdeFiltros(
            filtros,
            string.Empty);

        if (string.IsNullOrWhiteSpace(solicitudListado.CompaniaId))
            throw new ArgumentException(MensajeCompaniaIdRequerido, nameof(request));

        var metadata = CrearMetadataAuthorizationOpcional();
        var sponsorId = ExportarDetalleIncentivosPuntosJsonHelper.ObtenerSponsorIdParaCabecera(request);
        var usarGerentesParaDetalle = VentasIncentivosExportacionSolicitudFabrica.DebeUsarGerentesParaDetallePorPersona(solicitudListado);

        EscribirTrazaConsolaReportes("ExportarAsync INICIO (listado gRPC + detalle por persona en paralelo).");
        var cronometroExportacion = Stopwatch.StartNew();

        var jsonListado = await ObtenerJsonListadoDesdeVentasAsync(filtros, metadata, cancellationToken)
            .ConfigureAwait(false);

        using var documentoListado = JsonDocument.Parse(jsonListado);
        var elementosListado = ExportarDetalleIncentivosPuntosJsonHelper.ExtraerElementosArregloDatos(documentoListado.RootElement);
        var totalRegistros = elementosListado.Count;
        EscribirTrazaConsolaReportes(
            $"Listado JSON recibido y parseado: filas={totalRegistros} msDesdeInicioExportacion={cronometroExportacion.ElapsedMilliseconds}");

        var detallesJsonPorIndice = await ObtenerJsonDetallePorFilaEnParaleloAsync(
                filtros,
                elementosListado,
                usarGerentesParaDetalle,
                metadata,
                cancellationToken)
            .ConfigureAwait(false);

        EscribirTrazaConsolaReportes(
            $"Fase detalle por persona finalizada: filas={totalRegistros} msDesdeInicioExportacion={cronometroExportacion.ElapsedMilliseconds}");

        var documentosDetalle = new List<JsonDocument>();
        try
        {
            var detallesPorIndice = ExportarDetalleIncentivosPuntosJsonHelper.MaterializarElementosDetalleDesdeTextoJson(
                detallesJsonPorIndice,
                documentosDetalle);
            var columnasGrupo = ExportarDetalleIncentivosPuntosJsonHelper.ResolverYExpandirColumnasCatalogo(
                detallesPorIndice,
                usarGerentesParaDetalle);
            ExportarDetalleIncentivosPuntosJsonHelper.EscribirDiagnosticoColumnasCatalogoExportacionDetallePuntos(
                detallesPorIndice,
                usarGerentesParaDetalle,
                columnasGrupo);
            var filasExcel = ExportarDetalleIncentivosPuntosJsonHelper.ConstruirFilasExcel(
                elementosListado,
                detallesPorIndice,
                columnasGrupo);

            return await GenerarLibroExcelDetallePuntosAsync(
                    new ParametrosCabeceraLibroExcelDetallePuntos(
                        request,
                        filtros,
                        solicitudListado,
                        sponsorId),
                    new ParametrosTablaLibroExcelDetallePuntos(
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
        JsonElement filtros,
        Metadata? metadata,
        CancellationToken cancellationToken)
    {
        try
        {
            EscribirTrazaConsolaReportes("Invocando ConsultarDetalleListadoParaExportacionAsync (gRPC Ventas)…");
            var solicitudJson = VentasIncentivosExportacionSolicitudFabrica.CrearSolicitudIncentivosPuntosJsonDesdeFiltros(filtros);
            var grpc = new IncentivosPuntosExportacionSolicitud { SolicitudJson = solicitudJson };
            var respuestaListado = await _ventasIncentivosPuntosGrpc
                .ConsultarDetalleListadoParaExportacionAsync(grpc, metadata, cancellationToken)
                .ConfigureAwait(false);
            var json = string.IsNullOrWhiteSpace(respuestaListado.DatosJson) ? "[]" : respuestaListado.DatosJson;
            EscribirTrazaConsolaReportes($"ConsultarDetalleListadoParaExportacionAsync terminó: longitudJson={json.Length}");
            return json;
        }
        catch (NotSupportedException ex)
        {
            EscribirTrazaConsolaReportes($"FALLO listado: cliente gRPC no configurado ({ex.Message})");
            throw CrearErrorOperacionClienteGrpcNoDisponible(ex);
        }
    }

    /// <summary>
    /// Por cada fila del listado consulta el detalle por persona y guarda el texto JSON del primer elemento (sin retener <see cref="JsonElement"/> ligados a documentos dispuestos).
    /// </summary>
    private async Task<string?[]> ObtenerJsonDetallePorFilaEnParaleloAsync(
        JsonElement filtros,
        List<JsonElement> elementosListado,
        bool usarGerentesParaDetalle,
        Metadata? metadata,
        CancellationToken cancellationToken)
    {
        var totalRegistros = elementosListado.Count;
        var salida = new string?[totalRegistros];
        if (totalRegistros == 0)
            return salida;

        const int paralelismoDetalle = 4;
        EscribirTrazaConsolaReportes(
            $"Iniciando detalle por persona en paralelo: totalFilas={totalRegistros} maxDegreeOfParallelism={paralelismoDetalle}");

        try
        {
            await Parallel.ForEachAsync(
                    Enumerable.Range(0, totalRegistros),
                    new ParallelOptions { MaxDegreeOfParallelism = paralelismoDetalle, CancellationToken = cancellationToken },
                    async (indice, ct) =>
                    {
                        var idPersona = ExportarDetalleIncentivosPuntosJsonHelper.ObtenerIdPersonaListado(elementosListado[indice]);
                        if (string.IsNullOrWhiteSpace(idPersona))
                            return;

                        var cronometroFila = Stopwatch.StartNew();
                        EscribirTrazaConsolaReportes(
                            $"Detalle fila {indice + 1}/{totalRegistros} idPersona={idPersona} INICIO gRPC");

                        try
                        {
                            var solicitudJson = VentasIncentivosExportacionSolicitudFabrica.CrearSolicitudIncentivosPuntosJsonParaDetallePorPersona(
                                filtros,
                                idPersona,
                                usarGerentesParaDetalle);
                            var grpcDetalle = new IncentivosPuntosExportacionSolicitud { SolicitudJson = solicitudJson };

                            var respuestaDetalle = await _ventasIncentivosPuntosGrpc
                                .ConsultarDetallePorPersonaParaExportacionAsync(grpcDetalle, metadata, ct)
                                .ConfigureAwait(false);
                            var jsonDetalle = string.IsNullOrWhiteSpace(respuestaDetalle.DatosJson)
                                ? "[]"
                                : respuestaDetalle.DatosJson;

                            using var docDetalle = JsonDocument.Parse(jsonDetalle);
                            var items = ExportarDetalleIncentivosPuntosJsonHelper.ExtraerElementosArregloDatos(docDetalle.RootElement);
                            if (items.Count > 0)
                                salida[indice] = items[0].GetRawText();

                            EscribirTrazaConsolaReportes(
                                $"Detalle fila {indice + 1}/{totalRegistros} idPersona={idPersona} OK ms={cronometroFila.ElapsedMilliseconds}");
                        }
                        catch (OperationCanceledException)
                        {
                            throw;
                        }
                        catch (RpcException r)
                        {
                            EscribirTrazaConsolaReportes(
                                $"Detalle fila {indice + 1}/{totalRegistros} idPersona={idPersona} FALLO ms={cronometroFila.ElapsedMilliseconds} RpcStatus={r.StatusCode} detail={r.Status.Detail}");
                            throw;
                        }
                        catch (Exception ex)
                        {
                            var rpc = ex is ErrorOperacionException eoe && eoe.InnerException is RpcException r
                                ? $" RpcStatus={r.StatusCode} detail={r.Status.Detail}"
                                : string.Empty;
                            EscribirTrazaConsolaReportes(
                                $"Detalle fila {indice + 1}/{totalRegistros} idPersona={idPersona} FALLO ms={cronometroFila.ElapsedMilliseconds} tipo={ex.GetType().Name} msg={ex.Message}{rpc}");
                            throw;
                        }
                    })
                .ConfigureAwait(false);
        }
        catch (NotSupportedException ex)
        {
            EscribirTrazaConsolaReportes($"FALLO fase paralela: cliente gRPC no configurado ({ex.Message})");
            throw CrearErrorOperacionClienteGrpcNoDisponible(ex);
        }

        return salida;
    }

    /// <summary>
    /// Arma cabecera, filtros y tabla en el builder de Excel; un solo bloque try/catch para errores de generación.
    /// </summary>
    private async Task<(byte[] ArchivoBytes, int TotalRegistros)> GenerarLibroExcelDetallePuntosAsync(
        ParametrosCabeceraLibroExcelDetallePuntos cabecera,
        ParametrosTablaLibroExcelDetallePuntos tabla,
        CancellationToken cancellationToken)
    {
        var fechaInicio = ExportarDetalleIncentivosPuntosJsonHelper.ParsearFechaDesdeFiltros(cabecera.Filtros, "fechaInicio", "fechaInicioIso");
        var fechaFin = ExportarDetalleIncentivosPuntosJsonHelper.ParsearFechaDesdeFiltros(cabecera.Filtros, "fechaFin", "fechaFinIso");

        var (nombreSponsor, logoSponsor) = await ObtenerNombreYLogoSponsorSiAplicaAsync(cabecera.SponsorId, cancellationToken)
            .ConfigureAwait(false);

        var nombreColumnas = DetalleIncentivosPuntosExcelBuilder.CalcularNumeroColumnasAnchoCabecera(tabla.ColumnasGrupo.Count);
        string? textoVendedoresParaCabecera = null;
        if (cabecera.SolicitudListado.Vendedores.Count > 0)
            textoVendedoresParaCabecera = ExportarDetalleIncentivosPuntosJsonHelper.ResolverNombresPersonasParaCabecera(
                tabla.ElementosListado,
                cabecera.SolicitudListado.Vendedores);

        try
        {
            return EscribirLibroExcelDetallePuntos(
                cabecera,
                tabla,
                new ContextoCabeceraLibroExcelDetallePuntos(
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

    private (byte[] ArchivoBytes, int TotalRegistros) EscribirLibroExcelDetallePuntos(
        ParametrosCabeceraLibroExcelDetallePuntos cabecera,
        ParametrosTablaLibroExcelDetallePuntos tabla,
        ContextoCabeceraLibroExcelDetallePuntos contextoCabecera)
    {
        AplicarConfiguracionExcelParaDetallePuntos();

        var titulo = string.IsNullOrWhiteSpace(cabecera.Request.NombreReporte)
            ? TituloReportePredeterminado
            : cabecera.Request.NombreReporte.Trim();

        _excelBuilder.AddHeader(titulo, contextoCabecera.FechaInicio, contextoCabecera.FechaFin);
        if (contextoCabecera.LogoSponsor is { Length: > 0 })
            _excelBuilder.AddLogo(contextoCabecera.LogoSponsor);
        if (!string.IsNullOrWhiteSpace(contextoCabecera.NombreSponsor))
            _excelBuilder.AddSponsorNombre(contextoCabecera.NombreSponsor);

        var filtrosCabecera = ExportarDetalleIncentivosPuntosJsonHelper.ConstruirListaFiltrosCabecera(
            cabecera.SolicitudListado,
            contextoCabecera.FechaInicio,
            contextoCabecera.FechaFin,
            contextoCabecera.TextoVendedoresParaCabecera);
        _excelBuilder.SetFiltrosProductosYZonificacion(null, null, null, filtrosCabecera);

        var filaCuerpo = _excelBuilder.PrepararCabeceraEstandarSinTabla(contextoCabecera.NumeroColumnasAnchoCabecera);
        var hoja = _excelBuilder.ObtenerHojaActivaParaContenidoAdicional();
        var colInicio = _excelBuilder.ObtenerColumnaInicioContenidoExportacion();

        DetalleIncentivosPuntosExcelBuilder.EscribirTabla(
            hoja,
            filaCuerpo,
            colInicio,
            tabla.ColumnasGrupo,
            tabla.FilasExcel);

        _excelBuilder.RecalcularAlturaFilasFiltrosCabecera(contextoCabecera.NumeroColumnasAnchoCabecera);
        return (_excelBuilder.Build(), tabla.TotalRegistros);
    }

    private void AplicarConfiguracionExcelParaDetallePuntos()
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
    /// Traza en consola (Reportes) para correlacionar exportación con logs del cliente gRPC y del servidor Ventas.
    /// </summary>
    private static void EscribirTrazaConsolaReportes(string mensaje) =>
        Console.WriteLine($"{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ss.fffZ} [Reportes export detalle puntos] {mensaje}");

    /// <summary>
    /// Valores ya resueltos para pintar cabecera, filtros y anchos del Excel de detalle internacional.
    /// </summary>
    private sealed record ContextoCabeceraLibroExcelDetallePuntos(
        DateTime? FechaInicio,
        DateTime? FechaFin,
        byte[]? LogoSponsor,
        string? NombreSponsor,
        int NumeroColumnasAnchoCabecera,
        string? TextoVendedoresParaCabecera);
}
