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
    /// Orden: 1) Zona explícita, 2) Region explícita, 3) FiltrosDinamicos.zona, 4) FiltrosDinamicos.region
    /// </summary>
    public static Guid? ExtraerIdJerarquiaZona(ConsultarDigitalizacionRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.Zona) && Guid.TryParse(request.Zona, out var zonaGuid) && zonaGuid != Guid.Empty)
            return zonaGuid;
        if (!string.IsNullOrWhiteSpace(request.Region) && Guid.TryParse(request.Region, out var regionGuid) && regionGuid != Guid.Empty)
            return regionGuid;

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

    /// <summary>
    /// Extrae la lista de valores de grupos de producto desde el request.
    /// Orden: 1) GruposProducto (lista explícita), 2) FiltrosDinamicos.gruposProducto (array)
    /// </summary>
    public static IEnumerable<object?> ExtraerValoresGruposProducto(ConsultarDigitalizacionRequest request)
    {
        if (request.GruposProducto != null && request.GruposProducto.Any())
            return request.GruposProducto.Where(g => !string.IsNullOrWhiteSpace(g)).Cast<object?>();
        return ExtraerValoresArrayDeFiltrosDinamicos(request.FiltrosDinamicos, "gruposProducto");
    }

    /// <summary>
    /// Extrae la lista de valores de productos desde el request.
    /// </summary>
    public static IEnumerable<object?> ExtraerValoresProductos(ConsultarDigitalizacionRequest request)
    {
        if (request.Productos != null && request.Productos.Any())
            return request.Productos.Where(p => !string.IsNullOrWhiteSpace(p)).Cast<object?>();
        return ExtraerValoresArrayDeFiltrosDinamicos(request.FiltrosDinamicos, "productos");
    }

    /// <summary>
    /// Extrae códigos de estado desde FiltrosDinamicos.estados (array).
    /// </summary>
    public static List<string> ExtraerEstadosDesdeFiltrosDinamicos(Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        if (filtrosDinamicos == null || filtrosDinamicos.Count == 0)
            return [];

        if (filtrosDinamicos.TryGetValue("estados", out var arr) && arr.ValueKind == JsonValueKind.Array)
        {
            var lista = new List<string>();
            foreach (var item in arr.EnumerateArray())
            {
                var s = item.ValueKind == JsonValueKind.String ? item.GetString() : item.GetRawText()?.Trim('"');
                if (!string.IsNullOrWhiteSpace(s))
                    lista.Add(s.Trim());
            }
            return lista.Distinct().ToList();
        }
        return [];
    }

    /// <summary>
    /// Extrae la lista de valores de planes desde el request.
    /// </summary>
    public static IEnumerable<object?> ExtraerValoresPlanes(ConsultarDigitalizacionRequest request)
    {
        if (request.Planes != null && request.Planes.Any())
            return request.Planes.Where(pl => !string.IsNullOrWhiteSpace(pl)).Cast<object?>();
        return ExtraerValoresArrayDeFiltrosDinamicos(request.FiltrosDinamicos, "planes");
    }

    private static object? ObtenerValorDeJsonElement(JsonElement item)
    {
        if (item.ValueKind == JsonValueKind.Number && item.TryGetInt32(out var num))
            return num;
        if (item.ValueKind == JsonValueKind.String)
            return item.GetString();
        return item.GetRawText()?.Trim('"');
    }

    private static bool EsValorValidoParaFiltro(object? valor)
    {
        if (valor == null)
            return false;
        if (valor is int n)
            return n > 0;
        return !string.IsNullOrWhiteSpace(valor.ToString());
    }

    private static IEnumerable<object?> ExtraerValoresDeUnArray(JsonElement elemento)
    {
        foreach (var item in elemento.EnumerateArray())
        {
            var valor = ObtenerValorDeJsonElement(item);
            if (EsValorValidoParaFiltro(valor))
                yield return valor;
        }
    }

    private static IEnumerable<object?> ExtraerValoresArrayDeFiltrosDinamicos(
        Dictionary<string, JsonElement>? filtrosDinamicos,
        params string[] clavesBuscar)
    {
        if (filtrosDinamicos == null || filtrosDinamicos.Count == 0)
            yield break;

        foreach (var clave in clavesBuscar)
        {
            if (!filtrosDinamicos.TryGetValue(clave, out var elemento) || elemento.ValueKind != JsonValueKind.Array)
                continue;

            foreach (var valor in ExtraerValoresDeUnArray(elemento))
                yield return valor;
            yield break;
        }
    }

}
