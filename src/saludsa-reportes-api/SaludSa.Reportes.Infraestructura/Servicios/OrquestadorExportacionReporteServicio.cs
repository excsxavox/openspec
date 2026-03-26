using System.Text.Json;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Orquesta la exportación de reportes: validación, generación del archivo y auditoría.
/// </summary>
public sealed class OrquestadorExportacionReporteServicio : IOrquestadorExportacionReporteServicio
{
    private const string ClaveReporte = "Reporte";
    private const string ClaveAccion = "Accion";
    private const string ClaveFormato = "Formato";
    private const string ClaveNombreArchivo = "NombreArchivo";
    private const string ClaveTamanoBytes = "TamanoBytes";
    private const string ClaveError = "Error";
    private const string ExtensionXlsx = ".xlsx";
    private const string AccionExportar = "Exportar";
    private const string ResultadoExitoso = "Exitoso";
    private const string ResultadoValidacionFallida = "ValidacionFallida";
    private const string ResultadoError = "Error";
    private const string MensajeTipoExportacionNoSoportado = "Solo se soporta exportación a Excel por el momento";
    private const string MensajeNombreArchivoDebeTenerExtension = "El nombre del archivo debe tener extensión .xlsx";

    private readonly IExportService _exportService;
    private readonly ILoggerPort _logger;
    private readonly IRegistradorAuditoriaExportacion _registradorAuditoria;
    private readonly IObtenerDatosSponsorParaReporteServicio _obtenerDatosSponsor;

    /// <summary>
    /// Inicializa el orquestador.
    /// </summary>
    public OrquestadorExportacionReporteServicio(
        IExportService exportService,
        ILoggerPort logger,
        IRegistradorAuditoriaExportacion registradorAuditoria,
        IObtenerDatosSponsorParaReporteServicio obtenerDatosSponsor)
    {
        _exportService = exportService ?? throw new ArgumentNullException(nameof(exportService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _registradorAuditoria = registradorAuditoria ?? throw new ArgumentNullException(nameof(registradorAuditoria));
        _obtenerDatosSponsor = obtenerDatosSponsor ?? throw new ArgumentNullException(nameof(obtenerDatosSponsor));
    }

    /// <inheritdoc />
    public async Task<ExportacionReporteResultado> EjecutarExportacionAsync<TRequest, TItem>(
        ExportarReporteRequest request,
        TipoReporte tipoReporte,
        string nombreReporte,
        string tipoReporteAuditoria,
        CancellationToken cancellationToken = default) where TRequest : class
    {
        var errorValidacion = ValidarRequestExportacion(request);
        if (errorValidacion != null)
        {
            await _registradorAuditoria.RegistrarAsync(
                new RegistrarAuditoriaExportacionRequest(tipoReporteAuditoria, null, ExtraerFiltrosParaAuditoria(request), request.NombreArchivo, null, null, ResultadoValidacionFallida, "Validación de request fallida"),
                cancellationToken);
            return ExportacionReporteResultado.ErrorValidacion(errorValidacion);
        }

        // Siempre usar formato Rpt{Tipo}_{nombreSponsor}_{usuario}_{fecha}_{secuencial}.xlsx para el archivo de salida
        var sponsorId = ExtraerSponsorIdDesdeRequest(request);
        var (nombreSponsor, _) = await _obtenerDatosSponsor.ObtenerNombreYLogoAsync(sponsorId, cancellationToken);
        var nombreArchivo = await _registradorAuditoria.GenerarNombreArchivoAsync(
            tipoReporte.ToString(),
            nombreSponsor,
            cancellationToken: cancellationToken);
        request = request with { NombreArchivo = nombreArchivo };

        LogInicioExportacion(nombreReporte, request);

        try
        {
            var (archivoBytes, cantidadRegistros) = await _exportService.ExportAsync<TRequest, TItem>(tipoReporte, request, cancellationToken);

            LogFinExportacion(nombreReporte, request.NombreArchivo, archivoBytes.Length);
            await _registradorAuditoria.RegistrarAsync(
                new RegistrarAuditoriaExportacionRequest(tipoReporteAuditoria, null, ExtraerFiltrosParaAuditoria(request), request.NombreArchivo, archivoBytes.Length, cantidadRegistros, ResultadoExitoso),
                cancellationToken);

            return ExportacionReporteResultado.Exitoso(archivoBytes, request.NombreArchivo, cantidadRegistros);
        }
        catch (ArgumentException ex)
        {
            await _registradorAuditoria.RegistrarAsync(
                new RegistrarAuditoriaExportacionRequest(tipoReporteAuditoria, null, ExtraerFiltrosParaAuditoria(request), request.NombreArchivo, null, null, ResultadoValidacionFallida, ex.Message),
                cancellationToken);
            _logger.Warning("Error de validación en exportación", new Dictionary<string, string> { { ClaveError, ex.Message } });
            return ExportacionReporteResultado.ErrorValidacion(ex.Message);
        }
        catch (Exception ex)
        {
            await _registradorAuditoria.RegistrarAsync(
                new RegistrarAuditoriaExportacionRequest(tipoReporteAuditoria, null, ExtraerFiltrosParaAuditoria(request), request.NombreArchivo, null, null, ResultadoError, ex.Message),
                cancellationToken);
            _logger.Error($"Error al exportar {nombreReporte}", ex, new Dictionary<string, string> { { ClaveReporte, nombreReporte }, { ClaveError, ex.Message } });
            return ExportacionReporteResultado.Error(ex.Message);
        }
    }

    /// <summary>
    /// Extrae el ID del sponsor desde el request (SponsorId o desde Filtros: sponsors, sponsorId).
    /// </summary>
    private static string? ExtraerSponsorIdDesdeRequest(ExportarReporteRequest request)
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

    private static object? ExtraerFiltrosParaAuditoria(ExportarReporteRequest request) =>
        request.Filtros.ValueKind != JsonValueKind.Null && request.Filtros.ValueKind != JsonValueKind.Undefined
            ? JsonSerializer.Deserialize<object>(request.Filtros.GetRawText())
            : null;

    private static string? ValidarRequestExportacion(ExportarReporteRequest request)
    {
        if (request.TipoExportacion != ExportType.Excel)
            return MensajeTipoExportacionNoSoportado;
        // Si se proporciona nombre, debe tener extensión .xlsx; si está vacío, se genera después
        if (!string.IsNullOrWhiteSpace(request.NombreArchivo) &&
            !request.NombreArchivo.EndsWith(ExtensionXlsx, StringComparison.OrdinalIgnoreCase))
            return MensajeNombreArchivoDebeTenerExtension;
        return null;
    }

    private void LogInicioExportacion(string nombreReporte, ExportarReporteRequest request) =>
        _logger.Info($"Exportación de reporte de {nombreReporte} iniciada", new Dictionary<string, string>
        {
            { ClaveReporte, nombreReporte },
            { ClaveAccion, AccionExportar },
            { ClaveFormato, request.TipoExportacion.ToString() },
            { ClaveNombreArchivo, request.NombreArchivo }
        });

    private void LogFinExportacion(string nombreReporte, string nombreArchivo, int tamanoBytes) =>
        _logger.Info($"Exportación de reporte de {nombreReporte} completada", new Dictionary<string, string>
        {
            { ClaveReporte, nombreReporte },
            { ClaveNombreArchivo, nombreArchivo },
            { ClaveTamanoBytes, tamanoBytes.ToString() }
        });
}
