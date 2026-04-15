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
            _ => controlador.StatusCode(StatusCodes.Status502BadGateway, rex.Status.Detail)
        };
    }
}
