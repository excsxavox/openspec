using System.Globalization;
using System.Text.Json;
using Grpc.Core;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Utilidades compartidas para controladores de exportación Excel de incentivos (gRPC hacia Ventas).
/// </summary>
internal static class IncentivosExportacionControladorHelper
{
    internal const string ContentTypeExcel = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    /// <summary>
    /// Obtiene el JSON de solicitud a partir del cuerpo HTTP; si no hay cuerpo válido devuelve <c>{}</c>.
    /// </summary>
    internal static string NormalizarSolicitudJson(JsonElement? body) =>
        body is { ValueKind: not JsonValueKind.Undefined and not JsonValueKind.Null }
            ? body.Value.GetRawText()
            : "{}";

    /// <summary>
    /// Propaga el encabezado <c>Authorization</c> hacia la llamada gRPC cuando existe.
    /// </summary>
    internal static Metadata? CrearMetadataAutorizacion(HttpRequest request)
    {
        var auth = request.Headers.Authorization.ToString();
        return string.IsNullOrWhiteSpace(auth)
            ? null
            : new Metadata { { "Authorization", auth } };
    }

    /// <summary>
    /// Interpreta fechas en ISO devueltas por Ventas para el encabezado del Excel.
    /// </summary>
    internal static (DateTime? FechaDesde, DateTime? FechaHasta) ParsearRangoFechasDesdeIso(
        string? fechaDesdeIso,
        string? fechaHastaIso)
    {
        DateTime? fechaDesde = null;
        if (!string.IsNullOrWhiteSpace(fechaDesdeIso)
            && DateTime.TryParse(fechaDesdeIso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var fd))
        {
            fechaDesde = fd;
        }

        DateTime? fechaHasta = null;
        if (!string.IsNullOrWhiteSpace(fechaHastaIso)
            && DateTime.TryParse(fechaHastaIso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var fh))
        {
            fechaHasta = fh;
        }

        return (fechaDesde, fechaHasta);
    }

    internal static string? NormalizarSponsorId(string? sponsorId) =>
        string.IsNullOrWhiteSpace(sponsorId) ? null : sponsorId;

    /// <summary>
    /// Orquesta la obtención de datos vía gRPC, la generación del <c>.xlsx</c> y la respuesta <see cref="FileResult"/>.
    /// </summary>
    /// <param name="controlador">Controlador que devuelve el archivo.</param>
    /// <param name="loggerEventGrid">Logger para errores de operación.</param>
    /// <param name="request">Petición HTTP (para <c>Authorization</c> hacia gRPC).</param>
    /// <param name="obtenerDatosDesdeVentasGrpc">Invocación al cliente gRPC que rellena el bundle.</param>
    /// <param name="exportarExcelAsync">Servicio de infraestructura que arma el libro.</param>
    /// <param name="opciones">Prefijo del archivo y mensaje si falla la exportación.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    internal static async Task<IActionResult> EjecutarExportacionExcelConsultaYTotalAsync(
        ControllerBase controlador,
        ILoggerPort loggerEventGrid,
        HttpRequest request,
        Func<Metadata?, CancellationToken, Task<ExportacionIncentivosConsultaYTotalBundle>> obtenerDatosDesdeVentasGrpc,
        Func<string, string, string, DateTime?, DateTime?, string?, CancellationToken, Task<byte[]>> exportarExcelAsync,
        ExportacionExcelConsultaYTotalOpciones opciones,
        CancellationToken cancellationToken)
    {
        try
        {
            var metadata = CrearMetadataAutorizacion(request);
            var datos = await obtenerDatosDesdeVentasGrpc(metadata, cancellationToken).ConfigureAwait(false);
            var (fechaDesde, fechaHasta) = ParsearRangoFechasDesdeIso(datos.FechaDesdeIso, datos.FechaHastaIso);
            var sponsorId = NormalizarSponsorId(datos.SponsorId);
            var bytes = await exportarExcelAsync(
                    datos.DatosConsultarJson,
                    datos.DatosTotalJson,
                    datos.FiltrosJson,
                    fechaDesde,
                    fechaHasta,
                    sponsorId,
                    cancellationToken)
                .ConfigureAwait(false);
            var nombreArchivo = $"{opciones.PrefijoNombreArchivoSinExtension}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.xlsx";
            return controlador.File(bytes, ContentTypeExcel, nombreArchivo);
        }
        catch (ErrorOperacionException ex)
        {
            return ResolverExportacionError(controlador, loggerEventGrid, ex, opciones.MensajeErrorOperacionLog);
        }
    }

    /// <summary>
    /// Mapea <see cref="ErrorOperacionException"/> (incluido envoltorio de <see cref="RpcException"/>) a respuesta HTTP.
    /// </summary>
    internal static IActionResult ResolverExportacionError(
        ControllerBase controlador,
        ILoggerPort logger,
        ErrorOperacionException ex,
        string mensajeLog)
    {
        if (ex.InnerException is RpcException rex)
        {
            return MapearRpcAAccion(controlador, rex);
        }

        logger.Error(mensajeLog, ex);
        return controlador.StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
    }

    internal static IActionResult MapearRpcAAccion(ControllerBase controlador, RpcException rex)
    {
        return rex.StatusCode switch
        {
            global::Grpc.Core.StatusCode.InvalidArgument => controlador.BadRequest(rex.Status.Detail),
            global::Grpc.Core.StatusCode.PermissionDenied => controlador.Forbid(),
            global::Grpc.Core.StatusCode.Unauthenticated => controlador.Unauthorized(),
            global::Grpc.Core.StatusCode.DeadlineExceeded => controlador.StatusCode(
                StatusCodes.Status504GatewayTimeout,
                string.IsNullOrEmpty(rex.Status.Detail)
                    ? "Tiempo de espera agotado al obtener datos en Ventas (gRPC)."
                    : rex.Status.Detail),
            global::Grpc.Core.StatusCode.Cancelled => controlador.StatusCode(
                StatusCodes.Status502BadGateway,
                string.IsNullOrEmpty(rex.Status.Detail)
                    ? "La solicitud a Ventas fue cancelada antes de completar la exportación."
                    : rex.Status.Detail),
            _ => controlador.StatusCode(StatusCodes.Status502BadGateway, rex.Status.Detail)
        };
    }
}
