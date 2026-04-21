using System.Text.Json;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Aplica <c>IdUsuarioVendedorConsulta</c> desde <see cref="ConsultarIncentivosPorAgenciaRequest.FiltrosDinamicos"/> cuando el front envía el vendedor explícito (API <c>incentivo-mis-ventas</c>).
/// </summary>
public static class IncentivosMisVentasFiltroVendedorConsultaDinamicoHelper
{
    private static readonly string[] ClavesIdVendedor =
    {
        "idVendedor",
        "id_vendedor",
        "idUsuarioVendedor",
        "id_usuario_vendedor",
        "idVendedorConsulta",
        "id_vendedor_consulta"
    };

    /// <summary>
    /// Si hay un GUID válido en alguna clave conocida, asigna <see cref="ConsultarIncentivosPorAgenciaSolicitudDto.IdUsuarioVendedorConsulta"/>.
    /// </summary>
    /// <param name="solicitud">Solicitud con <c>filtrosDinamicos</c> opcionales.</param>
    /// <param name="loggerPort">Logger para registrar fallos al interpretar <see cref="JsonElement"/> (p. ej. estado inválido del documento).</param>
    public static void AplicarIdVendedorDesdeFiltrosDinamicosSiViene(
        ConsultarIncentivosPorAgenciaRequest solicitud,
        ILoggerPort loggerPort)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        ArgumentNullException.ThrowIfNull(loggerPort);
        var ext = solicitud.FiltrosDinamicos;
        if (ext == null || ext.Count == 0)
        {
            return;
        }

        foreach (var clave in ClavesIdVendedor)
        {
            if (!ext.TryGetValue(clave, out var el))
            {
                continue;
            }

            if (IntentarLeerGuidDesdeJsonElement(el, loggerPort, out var id) && id != Guid.Empty)
            {
                solicitud.IdUsuarioVendedorConsulta = id;
                return;
            }
        }
    }

    private static bool IntentarLeerGuidDesdeJsonElement(JsonElement el, ILoggerPort loggerPort, out Guid id)
    {
        id = Guid.Empty;
        try
        {
            if (el.ValueKind == JsonValueKind.String)
            {
                var s = el.GetString();
                return !string.IsNullOrWhiteSpace(s) && Guid.TryParse(s.Trim(), out id) && id != Guid.Empty;
            }

            if (el.ValueKind == JsonValueKind.Object && el.TryGetProperty("value", out var inner))
            {
                return IntentarLeerGuidDesdeJsonElement(inner, loggerPort, out id);
            }
        }
        catch (InvalidOperationException ex)
        {
            loggerPort.Error(
                "Error al leer GUID de vendedor desde filtros dinámicos (JsonElement inválido u operación no permitida).",
                ex);
            return false;
        }

        return false;
    }
}
