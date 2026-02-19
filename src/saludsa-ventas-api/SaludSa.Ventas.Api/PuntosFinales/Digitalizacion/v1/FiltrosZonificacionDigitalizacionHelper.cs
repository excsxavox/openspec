using System.Text.Json;

namespace SaludSa.Ventas.Api.PuntosFinales.Digitalizacion.v1;

/// <summary>
/// Helper para extraer IdJerarquiaZona e IdLugar desde el request de digitalización
/// y sus FiltrosDinamicos (region, zona, agencia, sucursal, lugar).
/// Sigue el mismo patrón que Reportes API.
/// </summary>
public static class FiltrosZonificacionDigitalizacionHelper
{
    private static readonly HashSet<string> ClavesZona = new(StringComparer.OrdinalIgnoreCase)
    {
        "zona", "region"
    };

    private static readonly HashSet<string> ClavesLugar = new(StringComparer.OrdinalIgnoreCase)
    {
        "agencia", "sucursal", "lugar"
    };

    /// <summary>
    /// Extrae IdJerarquiaZona del request.
    /// Orden: 1) Zona explícita, 2) FiltrosDinamicos.zona, 3) FiltrosDinamicos.region
    /// </summary>
    public static Guid? ExtraerIdJerarquiaZona(ConsultarDigitalizacionRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.Zona) && Guid.TryParse(request.Zona, out var zonaGuid) && zonaGuid != Guid.Empty)
            return zonaGuid;

        return ExtraerGuidDeFiltrosDinamicos(request.FiltrosDinamicos, ClavesZona);
    }

    /// <summary>
    /// Extrae IdLugar del request.
    /// Orden: 1) Lugar explícito, 2) FiltrosDinamicos.agencia, 3) FiltrosDinamicos.sucursal, 4) FiltrosDinamicos.lugar
    /// </summary>
    public static Guid? ExtraerIdLugar(ConsultarDigitalizacionRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.Lugar) && Guid.TryParse(request.Lugar, out var lugarGuid) && lugarGuid != Guid.Empty)
            return lugarGuid;

        return ExtraerGuidDeFiltrosDinamicos(request.FiltrosDinamicos, ClavesLugar);
    }

    private static Guid? ExtraerGuidDeFiltrosDinamicos(
        Dictionary<string, JsonElement>? filtrosDinamicos,
        HashSet<string> clavesBuscar)
    {
        if (filtrosDinamicos == null || filtrosDinamicos.Count == 0)
            return null;

        foreach (var clave in clavesBuscar)
        {
            if (!filtrosDinamicos.TryGetValue(clave, out var elemento))
                continue;

            var valor = ExtraerValorComoString(elemento);
            if (!string.IsNullOrWhiteSpace(valor) && Guid.TryParse(valor, out var guid) && guid != Guid.Empty)
                return guid;
        }

        return null;
    }

    private static string? ExtraerValorComoString(JsonElement elemento)
    {
        return elemento.ValueKind switch
        {
            JsonValueKind.String => elemento.GetString(),
            JsonValueKind.Number => elemento.TryGetInt32(out var i) ? i.ToString() : elemento.GetRawText(),
            JsonValueKind.Array => elemento.GetArrayLength() > 0 ? ExtraerValorComoString(elemento[0]) : null,
            _ => null
        };
    }
}
