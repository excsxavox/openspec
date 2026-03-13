using System.Text.Json;
using System.Text.Json.Nodes;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion;

/// <summary>
/// Filtra la respuesta de ficha cliente call center dejando solo los elementos cuyo companyId (idAffinity del sponsor en companiaNegocio) coincide con el valor indicado.
/// Recorre recursivamente la estructura (incluyendo datos anidados y contenido JSON en string) y filtra arrays que contienen objetos con companyId o company_id.
/// </summary>
internal static class FichaClienteCallCenterFiltroPorCompanyId
{
    private const string CompanyIdCamel = "companyId";
    private const string CompanyIdSnake = "company_id";
    private const string ContenidoPascal = "Contenido";
    private const string ContenidoCamel = "contenido";

    /// <summary>
    /// Filtra la respuesta dejando solo ítems donde companyId coincide con el idAffinity del sponsor.
    /// </summary>
    /// <param name="respuesta">Respuesta completa del call center.</param>
    /// <param name="companyIdFiltro">IdAffinity del sponsor (companyId a conservar).</param>
    /// <param name="opciones">Opciones de serialización JSON (opcional).</param>
    /// <returns>Nueva respuesta con solo los datos del sponsor indicado.</returns>
    public static FichaClienteCallCenterRespuestaPorCedula Filtrar(
        FichaClienteCallCenterRespuestaPorCedula respuesta,
        int companyIdFiltro,
        JsonSerializerOptions? opciones = null)
    {
        if (respuesta?.Resultados == null || respuesta.Resultados.Count == 0)
        {
            return new FichaClienteCallCenterRespuestaPorCedula(new List<FichaClienteCallCenterRespuesta>());
        }

        var options = opciones ?? new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        var node = JsonSerializer.SerializeToNode(respuesta, options);
        if (node == null)
        {
            return respuesta;
        }

        FiltrarNodoRecursivo(node, companyIdFiltro);
        var filtrada = JsonSerializer.Deserialize<FichaClienteCallCenterRespuestaPorCedula>(node, options);
        return filtrada ?? respuesta;
    }

    private static void FiltrarNodoRecursivo(JsonNode? node, int companyIdFiltro)
    {
        if (node == null)
        {
            return;
        }

        switch (node)
        {
            case JsonObject obj:
                FiltrarObjeto(obj, companyIdFiltro);
                break;
            case JsonArray arr:
                FiltrarArray(arr, companyIdFiltro);
                break;
            default:
                break;
        }
    }

    private static void FiltrarObjeto(JsonObject obj, int companyIdFiltro)
    {
        foreach (var kvp in obj.ToList())
        {
            var key = kvp.Key;
            var value = kvp.Value;

            if (value == null)
            {
                continue;
            }

            if (EsPropiedadContenido(key) && ProcesarPropiedadContenido(obj, key, value, companyIdFiltro))
            {
                continue;
            }

            FiltrarNodoRecursivo(value, companyIdFiltro);
        }
    }

    private static bool EsPropiedadContenido(string key) =>
        key == ContenidoPascal || key == ContenidoCamel;

    private static bool ContenidoTieneCompanyId(string? s) =>
        !string.IsNullOrEmpty(s) &&
        (s.Contains(CompanyIdCamel, StringComparison.OrdinalIgnoreCase) ||
         s.Contains(CompanyIdSnake, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Procesa la propiedad Contenido/contenido si es JSON con companyId. Devuelve true si se manejó (el caller debe continue).
    /// </summary>
    private static bool ProcesarPropiedadContenido(JsonObject obj, string key, JsonNode? value, int companyIdFiltro)
    {
        if (value is not JsonValue strVal)
        {
            return false;
        }

        var s = strVal.GetValue<string>();
        if (!ContenidoTieneCompanyId(s))
        {
            return false;
        }

        try
        {
            var innerNode = JsonNode.Parse(s);
            if (innerNode == null)
            {
                return true;
            }

            FiltrarNodoRecursivo(innerNode, companyIdFiltro);
            obj[key] = JsonValue.Create(innerNode.ToJsonString());
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                "Error al parsear el contenido JSON de la propiedad para filtrar por companyId.",
                ex);
        }

        return true;
    }

    private static void FiltrarArray(JsonArray arr, int companyIdFiltro)
    {
        for (var i = arr.Count - 1; i >= 0; i--)
        {
            FiltrarNodoRecursivo(arr[i], companyIdFiltro);
        }

        if (arr.Count == 0)
        {
            return;
        }

        var primero = arr[0] as JsonObject;
        if (primero == null)
        {
            return;
        }

        var companyId = ObtenerCompanyId(primero);
        if (companyId == null)
        {
            return;
        }

        for (var i = arr.Count - 1; i >= 0; i--)
        {
            var item = arr[i] as JsonObject;
            if (item == null)
            {
                continue;
            }

            var cid = ObtenerCompanyId(item);
            if (cid != null && cid.Value != companyIdFiltro)
            {
                arr.RemoveAt(i);
            }
        }
    }

    private static int? ObtenerCompanyId(JsonObject obj)
    {
        if (obj.TryGetPropertyValue(CompanyIdCamel, out var v) && v != null)
        {
            return ObtenerIntDeJsonNode(v);
        }

        if (obj.TryGetPropertyValue(CompanyIdSnake, out var v2) && v2 != null)
        {
            return ObtenerIntDeJsonNode(v2);
        }

        return null;
    }

    private static int? ObtenerIntDeJsonNode(JsonNode? node)
    {
        if (node == null)
        {
            return null;
        }

        if (node is JsonValue jv)
        {
            if (jv.TryGetValue<int>(out var i))
            {
                return i;
            }

            if (jv.TryGetValue<long>(out var l))
            {
                return (int)l;
            }

            if (jv.TryGetValue<double>(out var d))
            {
                return (int)d;
            }
        }

        return null;
    }
}
