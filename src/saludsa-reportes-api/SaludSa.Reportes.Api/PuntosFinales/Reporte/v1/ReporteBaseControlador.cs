using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.Servicios;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;
using Reportes.Api.Servicios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Api.PuntosFinales.Reporte.v1;

/// <summary>
/// Clase base abstracta con lógica compartida entre controladores de reportes.
/// </summary>
public abstract class ReporteBaseControlador : ControllerBase
{
    /// <summary>Clave para mensajes de error.</summary>
    protected const string ClaveError = "Error";

    /// <summary>Clave para el nombre del reporte.</summary>
    protected const string ClaveReporte = "Reporte";

    /// <summary>Clave para la acción.</summary>
    protected const string ClaveAccion = "Accion";

    /// <summary>Clave para el formato.</summary>
    protected const string ClaveFormato = "Formato";

    /// <summary>Clave para el nombre del archivo.</summary>
    protected const string ClaveNombreArchivo = "NombreArchivo";

    /// <summary>Clave para el tipo de exportación.</summary>
    protected const string ClaveTipoExportacion = "TipoExportacion";

    /// <summary>Clave para el tamaño en bytes.</summary>
    protected const string ClaveTamanoBytes = "TamanoBytes";

    /// <summary>Clave para el tipo de reporte.</summary>
    protected const string ClaveTipoReporte = "TipoReporte";

    /// <summary>Mensaje genérico de error de servidor.</summary>
    protected const string MensajeErrorServidor = "Error al procesar la solicitud";

    /// <summary>Mensaje cuando solo se soporta exportación a Excel.</summary>
    protected const string MensajeTipoExportacionNoSoportado = "Solo se soporta exportación a Excel por el momento";

    /// <summary>Mensaje de log cuando el tipo de exportación no es soportado.</summary>
    protected const string MensajeTipoExportacionNoSoportadoLog = "Tipo de exportación no soportado";

    /// <summary>Mensaje cuando el nombre de archivo es requerido.</summary>
    protected const string MensajeNombreArchivoRequerido = "El nombre del archivo es requerido";

    /// <summary>Extensión permitida para archivos Excel.</summary>
    protected const string ExtensionXlsx = ".xlsx";

    /// <summary>Mensaje cuando el archivo debe tener extensión .xlsx.</summary>
    protected const string MensajeNombreArchivoDebeTenerExtension = "El nombre del archivo debe tener extensión .xlsx";

    /// <summary>Acción de exportar.</summary>
    protected const string AccionExportar = "Exportar";

    /// <summary>Content-Type para archivos Excel.</summary>
    protected const string ContentTypeExcel = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    /// <summary>Acción de obtener filtros.</summary>
    protected const string AccionObtenerFiltros = "ObtenerFiltros";

    /// <summary>Resultado exitoso de operación.</summary>
    protected const string ResultadoExitoso = "Exitoso";

    /// <summary>Resultado de error de operación.</summary>
    protected const string ResultadoError = "Error";

    /// <summary>Resultado de validación fallida.</summary>
    protected const string ResultadoValidacionFallida = "ValidacionFallida";

    /// <summary>Mensaje de error de validación en exportación.</summary>
    protected const string MensajeErrorValidacionExportacionTexto = "Error de validación en exportación";

    /// <summary>Mensaje cuando el request del body es null.</summary>
    protected const string MensajeRequestRequerido = "El request es requerido";

    /// <summary>Opciones de serialización JSON compartidas.</summary>
    protected static readonly JsonSerializerOptions JsonSerializerOptions = new()
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip
    };

    private readonly ILoggerPort _loggerEventGrid;
    private readonly IRegistradorAuditoriaExportacion _registradorAuditoria;

    /// <summary>
    /// Casos de uso agrupados para reportes.
    /// </summary>
    protected readonly ReporteCasosDeUsoAgrupados CasosDeUso;

    /// <summary>
    /// Ejecutor de exportación de reportes.
    /// </summary>
    protected readonly IEjecutorExportacionReporteServicio EjecutorExportacion;

    /// <summary>
    /// Ejecutor de consulta de reportes.
    /// </summary>
    protected readonly IEjecutorConsultaReporteServicio EjecutorConsulta;

    /// <summary>
    /// Servicio de exportación para Excel.
    /// </summary>
    protected readonly ExportService ExportService;

    /// <summary>
    /// Inicializa la base con dependencias compartidas.
    /// </summary>
    protected ReporteBaseControlador(
        ILoggerPort loggerEventGrid,
        ReporteCasosDeUsoAgrupados casosDeUso,
        IEjecutorExportacionReporteServicio ejecutorExportacion,
        IEjecutorConsultaReporteServicio ejecutorConsulta,
        IRegistradorAuditoriaExportacion registradorAuditoria,
        ExportService exportService)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        CasosDeUso = casosDeUso ?? throw new ArgumentNullException(nameof(casosDeUso));
        EjecutorExportacion = ejecutorExportacion ?? throw new ArgumentNullException(nameof(ejecutorExportacion));
        EjecutorConsulta = ejecutorConsulta ?? throw new ArgumentNullException(nameof(ejecutorConsulta));
        _registradorAuditoria = registradorAuditoria ?? throw new ArgumentNullException(nameof(registradorAuditoria));
        ExportService = exportService ?? throw new ArgumentNullException(nameof(exportService));
    }

    /// <summary>
    /// Logger para Event Grid.
    /// </summary>
    protected ILoggerPort LoggerEventGrid => _loggerEventGrid;

    /// <summary>
    /// Registrador de auditoría de exportación.
    /// </summary>
    protected IRegistradorAuditoriaExportacion RegistradorAuditoria => _registradorAuditoria;

    /// <summary>
    /// Extrae los filtros del request de exportación para auditoría.
    /// </summary>
    protected static object? ExtraerFiltrosParaAuditoria(ExportarReporteRequest? request)
    {
        if (request == null)
            return null;

        return request.Filtros.ValueKind != JsonValueKind.Null &&
               request.Filtros.ValueKind != JsonValueKind.Undefined
            ? JsonSerializer.Deserialize<object>(request.Filtros.GetRawText())
            : null;
    }

    /// <summary>
    /// Valida las condiciones comunes de un request de exportación.
    /// </summary>
    /// <returns>BadRequestObjectResult con el error si la validación falla, null si es válido.</returns>
    protected BadRequestObjectResult? ValidarRequestExportacion(ExportarReporteRequest request)
    {
        if (request.TipoExportacion != ExportType.Excel)
        {
            _loggerEventGrid.Warning(MensajeTipoExportacionNoSoportadoLog, new Dictionary<string, string>
            {
                { ClaveTipoExportacion, request.TipoExportacion.ToString() }
            });
            return BadRequest(MensajeTipoExportacionNoSoportado);
        }

        if (string.IsNullOrWhiteSpace(request.NombreArchivo))
            return BadRequest(MensajeNombreArchivoRequerido);

        if (!request.NombreArchivo.EndsWith(ExtensionXlsx, StringComparison.OrdinalIgnoreCase))
            return BadRequest(MensajeNombreArchivoDebeTenerExtension);

        return null;
    }

    /// <summary>
    /// Registra el inicio de una exportación en el log.
    /// </summary>
    protected void LogInicioExportacion(string nombreReporte, ExportarReporteRequest request)
    {
        _loggerEventGrid.Info($"Exportación de reporte de {nombreReporte} iniciada", new Dictionary<string, string>
        {
            { ClaveReporte, nombreReporte },
            { ClaveAccion, AccionExportar },
            { ClaveFormato, request.TipoExportacion.ToString() },
            { ClaveNombreArchivo, request.NombreArchivo }
        });
    }

    /// <summary>
    /// Registra la finalización de una exportación en el log.
    /// </summary>
    protected void LogFinExportacion(string nombreReporte, string nombreArchivo, int tamanoBytes)
    {
        _loggerEventGrid.Info($"Exportación de reporte de {nombreReporte} completada", new Dictionary<string, string>
        {
            { ClaveReporte, nombreReporte },
            { ClaveNombreArchivo, nombreArchivo },
            { ClaveTamanoBytes, tamanoBytes.ToString() }
        });
    }

    /// <summary>
    /// Crea un request de auditoría de exportación con resultado exitoso.
    /// </summary>
    protected static RegistrarAuditoriaExportacionRequest CrearRequestAuditoriaExitoso(
        string tipoReporte,
        string? subreporte,
        object? filtros,
        string nombreArchivo,
        int tamanoBytes,
        int cantidadRegistros) =>
        new(tipoReporte, subreporte, filtros, nombreArchivo, tamanoBytes, cantidadRegistros, ResultadoExitoso);

    /// <summary>
    /// Crea un request de auditoría de exportación con resultado de validación fallida.
    /// </summary>
    protected static RegistrarAuditoriaExportacionRequest CrearRequestAuditoriaValidacionFallida(
        string tipoReporte,
        string? subreporte,
        object? filtros,
        string? nombreArchivo,
        string mensajeDetalle) =>
        new(tipoReporte, subreporte, filtros, nombreArchivo, null, null, ResultadoValidacionFallida, mensajeDetalle);

    /// <summary>
    /// Crea un request de auditoría de exportación con resultado de error.
    /// </summary>
    protected static RegistrarAuditoriaExportacionRequest CrearRequestAuditoriaError(
        string tipoReporte,
        string? subreporte,
        object? filtros,
        string? nombreArchivo,
        string mensajeDetalle) =>
        new(tipoReporte, subreporte, filtros, nombreArchivo, null, null, ResultadoError, mensajeDetalle);

    /// <summary>
    /// Extrae el total de registros de una respuesta API de manera dinámica usando reflexión.
    /// </summary>
    protected static int? ExtraerTotalRegistros(IActionResult resultado)
    {
        if (resultado is not OkObjectResult okResult || okResult.Value == null)
            return null;

        var valor = okResult.Value;
        var tipoValor = valor.GetType();

        if (!tipoValor.IsGenericType || tipoValor.GetGenericTypeDefinition() != typeof(RespuestaApi<>))
            return null;

        var propiedadData = tipoValor.GetProperty("Data");
        if (propiedadData == null)
            return null;

        var data = propiedadData.GetValue(valor);
        if (data == null)
            return null;

        var tipoData = data.GetType();

        if (tipoData.IsGenericType && tipoData.GetGenericTypeDefinition() == typeof(DatosPaginados<>))
            return ExtraerTotalRegistrosDesdeDatosPaginados(data);

        if (tipoData.IsGenericType && tipoData.GetGenericTypeDefinition() == typeof(List<>))
            return ExtraerCountDesdeLista(data);

        return null;
    }

    /// <summary>
    /// Extrae el total de registros desde DatosPaginados usando reflexión.
    /// </summary>
    protected static int? ExtraerTotalRegistrosDesdeDatosPaginados(object datosPaginados)
    {
        var propiedadPaginado = datosPaginados.GetType().GetProperty("Paginado");
        if (propiedadPaginado == null)
            return null;

        var paginado = propiedadPaginado.GetValue(datosPaginados);
        if (paginado == null)
            return null;

        var propiedadTotalRegistros = paginado.GetType().GetProperty("TotalRegistros");
        if (propiedadTotalRegistros == null)
            return null;

        var totalRegistros = propiedadTotalRegistros.GetValue(paginado);
        return totalRegistros is int total ? total : null;
    }

    /// <summary>
    /// Extrae el count desde una List usando reflexión.
    /// </summary>
    protected static int? ExtraerCountDesdeLista(object lista)
    {
        var propiedadCount = lista.GetType().GetProperty("Count");
        if (propiedadCount == null)
            return null;

        var count = propiedadCount.GetValue(lista);
        return count is int total ? total : null;
    }

    /// <summary>
    /// Delega al registrador de auditoría la grabación del evento.
    /// </summary>
    protected Task RegistrarAuditoriaExportacionDesdeRequestAsync(RegistrarAuditoriaExportacionRequest request, CancellationToken ct) =>
        _registradorAuditoria.RegistrarAsync(request, ct);
}
