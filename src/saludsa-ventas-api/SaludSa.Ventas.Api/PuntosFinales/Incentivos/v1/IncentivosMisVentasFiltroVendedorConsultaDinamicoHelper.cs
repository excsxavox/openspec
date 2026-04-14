using System.Text.Json;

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
    /// Si hay un GUID válido en alguna clave conocida, asigna <see cref="ConsultarIncentivosPorAgenciaSolicitudDto.IdUsuarioVendedorConsulta"/> (sustituye el valor previo).
    /// </summary>
    public static void AplicarIdVendedorDesdeFiltrosDinamicosSiViene(ConsultarIncentivosPorAgenciaRequest solicitud)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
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

            if (IntentarLeerGuidDesdeJsonElement(el, out var id) && id != Guid.Empty)
            {
                solicitud.IdUsuarioVendedorConsulta = id;
                return;
            }
        }
    }

    private static bool IntentarLeerGuidDesdeJsonElement(JsonElement el, out Guid id)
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
                return IntentarLeerGuidDesdeJsonElement(inner, out id);
            }
        }
        catch (InvalidOperationException)
        {
            return false;
        }

        return false;
    }
}
