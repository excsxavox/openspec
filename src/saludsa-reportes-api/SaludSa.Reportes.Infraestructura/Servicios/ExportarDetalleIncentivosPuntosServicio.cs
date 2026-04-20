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
/// Exporta el detalle de incentivos por puntos vía gRPC <c>VentasIncentivosPuntos</c> (listado y detalle por persona), misma carga que las APIs HTTP.
/// </summary>
public sealed class ExportarDetalleIncentivosPuntosServicio : IExportarDetalleIncentivosPuntosServicio
{
    private const string TituloReportePredeterminado = "Detalle de Incentivos";
    private const string MensajeCompaniaIdRequerido = "En filtros debe enviarse 'companiaId' (o 'idCompania').";

    private readonly IVentasIncentivosPuntosGrpcClient _ventasIncentivosPuntosGrpc;
    private readonly ExcelReporteBuilder _excelBuilder;
    private readonly IObtenerDatosSponsorParaReporteServicio _obtenerDatosSponsor;
    private readonly IResolverTextoPerfilFiltrosCabeceraIncentivosServicio _resolverTextoPerfilCabecera;
    private readonly IUsuariosGrpcClient _usuariosGrpc;
    private readonly IHttpContextAccessor? _httpContextAccessor;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa el servicio de exportación de detalle por puntos.
    /// </summary>
    /// <param name="usuariosGrpc">Cliente gRPC de Usuarios (nombres de lugar en cabecera del Excel).</param>
    public ExportarDetalleIncentivosPuntosServicio(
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
        var solicitudListado = VentasIncentivosExportacionSolicitudFabrica.CrearDesdeFiltros(
            filtros,
            string.Empty);

        if (string.IsNullOrWhiteSpace(solicitudListado.CompaniaId))
            throw new ArgumentException(MensajeCompaniaIdRequerido, nameof(request));

        var perfiles = ExportarReportePerfilesIncentivosResolver.ObtenerPerfilesEfectivos(request);
        IncentivosExportacionPerfilesValidador.AsegurarValidosOThrow(perfiles);
        var perfilesValidados = perfiles!;

        var metadata = CrearMetadataAuthorizationOpcional();
        var sponsorId = ExportarDetalleIncentivosPuntosJsonHelper.ObtenerSponsorIdParaCabecera(request);
        var usarGerentesParaDetalle = VentasIncentivosExportacionSolicitudFabrica.DebeUsarGerentesParaDetallePorPersona(solicitudListado);

        var jsonListado = await ObtenerJsonListadoDesdeVentasAsync(filtros, perfilesValidados, metadata, cancellationToken)
            .ConfigureAwait(false);

        using var documentoListado = JsonDocument.Parse(jsonListado);
        var elementosListado = ExportarDetalleIncentivosPuntosJsonHelper.ExtraerElementosArregloDatos(documentoListado.RootElement);
        var totalRegistros = elementosListado.Count;

        var detallesJsonPorIndice = await ObtenerJsonDetallePorFilaEnParaleloAsync(
                filtros,
                perfilesValidados,
                elementosListado,
                usarGerentesParaDetalle,
                metadata,
                cancellationToken)
            .ConfigureAwait(false);

        var documentosDetalle = new List<JsonDocument>();
        try
        {
            var detallesPorIndice = ExportarDetalleIncentivosPuntosJsonHelper.MaterializarElementosDetalleDesdeTextoJson(
                detallesJsonPorIndice,
                documentosDetalle);
            var columnasGrupo = ExportarDetalleIncentivosPuntosJsonHelper.ResolverYExpandirColumnasCatalogo(
                detallesPorIndice,
                usarGerentesParaDetalle);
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
        IReadOnlyList<PerfilIncentivoExportacionEntrada> perfiles,
        Metadata? metadata,
        CancellationToken cancellationToken)
    {
        try
        {
            var solicitudJson = VentasIncentivosExportacionSolicitudFabrica.CrearSolicitudIncentivosPuntosJsonDesdeFiltros(filtros);
            var grpc = new IncentivosPuntosExportacionSolicitud { SolicitudJson = solicitudJson };
            IncentivosExportacionPerfilesGrpcMapeador.AsignarAPuntos(perfiles, grpc);
            var respuestaListado = await _ventasIncentivosPuntosGrpc
                .ConsultarDetalleListadoParaExportacionAsync(grpc, metadata, cancellationToken)
                .ConfigureAwait(false);
            var json = string.IsNullOrWhiteSpace(respuestaListado.DatosJson) ? "[]" : respuestaListado.DatosJson;
            return json;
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
        JsonElement filtros,
        IReadOnlyList<PerfilIncentivoExportacionEntrada> perfiles,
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

                        var solicitudJson = VentasIncentivosExportacionSolicitudFabrica.CrearSolicitudIncentivosPuntosJsonParaDetallePorPersona(
                            filtros,
                            idPersona,
                            usarGerentesParaDetalle);
                        var grpcDetalle = new IncentivosPuntosExportacionSolicitud { SolicitudJson = solicitudJson };
                        IncentivosExportacionPerfilesGrpcMapeador.AsignarAPuntos(perfiles, grpcDetalle);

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

        string? textoPerfilCabecera = null;
        if (!string.IsNullOrWhiteSpace(cabecera.SolicitudListado.CodigoPerfil))
        {
            textoPerfilCabecera = await _resolverTextoPerfilCabecera
                .ResolverTextoParaCabeceraAsync(cabecera.SolicitudListado.CodigoPerfil, cancellationToken)
                .ConfigureAwait(false);
        }

        string? textoLugaresCabecera = null;
        if (cabecera.SolicitudListado.IdLugar.Count > 0)
        {
            textoLugaresCabecera = await IncentivosPuntosCabeceraLugaresResolver
                .ResolverTextoLugaresParaCabeceraAsync(_usuariosGrpc, cabecera.SolicitudListado.IdLugar, _logger, cancellationToken)
                .ConfigureAwait(false);
        }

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
                    textoVendedoresParaCabecera,
                    textoPerfilCabecera,
                    textoLugaresCabecera));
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

        var titulo = ExportarDetalleIncentivosPuntosJsonHelper.ResolverTituloReporteExcelIncentivosPuntos(
            cabecera.Request.NombreReporte,
            TituloReportePredeterminado);

        _excelBuilder.AddHeader(titulo, contextoCabecera.FechaInicio, contextoCabecera.FechaFin);
        if (contextoCabecera.LogoSponsor is { Length: > 0 })
            _excelBuilder.AddLogo(contextoCabecera.LogoSponsor);
        if (!string.IsNullOrWhiteSpace(contextoCabecera.NombreSponsor))
            _excelBuilder.AddSponsorNombre(contextoCabecera.NombreSponsor);

        var filtrosCabecera = ExportarDetalleIncentivosPuntosJsonHelper.ConstruirListaFiltrosCabecera(
            cabecera.SolicitudListado,
            contextoCabecera.TextoPerfilParaCabecera,
            contextoCabecera.TextoVendedoresParaCabecera,
            contextoCabecera.TextoLugaresParaCabecera);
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
    /// Valores ya resueltos para pintar cabecera, filtros y anchos del Excel de detalle internacional.
    /// </summary>
    private sealed record ContextoCabeceraLibroExcelDetallePuntos(
        DateTime? FechaInicio,
        DateTime? FechaFin,
        byte[]? LogoSponsor,
        string? NombreSponsor,
        int NumeroColumnasAnchoCabecera,
        string? TextoVendedoresParaCabecera,
        string? TextoPerfilParaCabecera,
        string? TextoLugaresParaCabecera);
}
