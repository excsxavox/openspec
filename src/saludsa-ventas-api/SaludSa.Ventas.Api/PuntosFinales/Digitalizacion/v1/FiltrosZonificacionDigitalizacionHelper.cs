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
    /// Extrae el valor de grupo de producto desde el request.
    /// Orden: 1) GrupoProducto (int), 2) GrupoProductoCodigoAffinity, 3) FiltrosDinamicos.grupoProducto/gruposProducto
    /// </summary>
    public static object? ExtraerValorGrupoProducto(ConsultarDigitalizacionRequest request)
    {
        if (request.GrupoProducto.HasValue && request.GrupoProducto.Value > 0)
            return request.GrupoProducto.Value;
        if (!string.IsNullOrWhiteSpace(request.GrupoProductoCodigoAffinity))
            return request.GrupoProductoCodigoAffinity;
        return ExtraerValorDeFiltrosDinamicos(request.FiltrosDinamicos, "grupoProducto", "gruposProducto");
    }

    /// <summary>
    /// Extrae el valor de producto desde el request.
    /// </summary>
    public static object? ExtraerValorProducto(ConsultarDigitalizacionRequest request)
    {
        if (request.Producto.HasValue && request.Producto.Value > 0)
            return request.Producto.Value;
        if (!string.IsNullOrWhiteSpace(request.ProductoCodigoAffinity))
            return request.ProductoCodigoAffinity;
        return ExtraerValorDeFiltrosDinamicos(request.FiltrosDinamicos, "producto", "productos");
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
    /// Extrae el valor de plan desde el request.
    /// </summary>
    public static object? ExtraerValorPlan(ConsultarDigitalizacionRequest request)
    {
        if (request.Plan.HasValue && request.Plan.Value > 0)
            return request.Plan.Value;
        if (!string.IsNullOrWhiteSpace(request.PlanCodigoAffinity))
            return request.PlanCodigoAffinity;
        return ExtraerValorDeFiltrosDinamicos(request.FiltrosDinamicos, "plan", "planes");
    }

    private static object? ExtraerValorDeFiltrosDinamicos(
        Dictionary<string, JsonElement>? filtrosDinamicos,
        params string[] clavesBuscar)
    {
        if (filtrosDinamicos == null || filtrosDinamicos.Count == 0)
            return null;

        foreach (var clave in clavesBuscar)
        {
            if (!filtrosDinamicos.TryGetValue(clave, out var elemento))
                continue;

            var valor = ExtraerValorComoString(elemento);
            if (!string.IsNullOrWhiteSpace(valor))
            {
                if (int.TryParse(valor, out var i) && i > 0)
                    return i;
                return valor;
            }
        }

        return null;
    }
}
