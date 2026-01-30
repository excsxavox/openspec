using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;

/// <summary>
/// Helper para operaciones de mapeo comunes en casos de uso de ventas
/// </summary>
public static class MappingHelper
{
    /// <summary>
    /// Obtiene un valor desde un diccionario usando una validación opcional de la clave
    /// </summary>
    /// <typeparam name="TKey">Tipo de la clave del diccionario</typeparam>
    /// <typeparam name="TValue">Tipo del valor del diccionario</typeparam>
    /// <param name="key">Clave a buscar</param>
    /// <param name="dict">Diccionario donde buscar</param>
    /// <param name="validacionKey">Función opcional para validar la clave antes de buscar</param>
    /// <returns>El valor encontrado o null si no existe o no pasa la validación</returns>
    public static TValue? ObtenerValorDesdeDiccionario<TKey, TValue>(
        TKey key,
        Dictionary<TKey, TValue> dict,
        Func<TKey, bool>? validacionKey = null)
        where TKey : notnull
    {
        if (validacionKey != null && !validacionKey(key))
        {
            return default;
        }

        return dict.TryGetValue(key, out var valor) ? valor : default;
    }

    /// <summary>
    /// Obtiene el nombre de un producto desde el diccionario
    /// </summary>
    public static string? ObtenerNombreProducto(int idProducto, Dictionary<int, string> productosDict)
    {
        return ObtenerValorDesdeDiccionario(idProducto, productosDict, key => key > 0);
    }

    /// <summary>
    /// Obtiene el nombre de un grupo de producto desde el diccionario
    /// </summary>
    public static string? ObtenerNombreGrupoProducto(int idGrupoProducto, Dictionary<int, string> gruposProductoDict)
    {
        return ObtenerValorDesdeDiccionario(idGrupoProducto, gruposProductoDict, key => key > 0);
    }

    /// <summary>
    /// Obtiene el nombre de un plan desde el diccionario de planes completos
    /// Si no se encuentra el plan en el diccionario, retorna null (el llamador puede usar un fallback)
    /// </summary>
    public static string? ObtenerNombrePlan(int idPlan, Dictionary<int, PlanCompletoInfo> planesCompletosDict)
    {
        if (idPlan <= 0)
        {
            return null;
        }

        var planInfo = ObtenerValorDesdeDiccionario(idPlan, planesCompletosDict, key => key > 0);
        
        // Si se encontró el plan pero el nombre está vacío, retornar null para que el llamador use fallback
        if (planInfo != null && !string.IsNullOrWhiteSpace(planInfo.PlanNombre))
        {
            return planInfo.PlanNombre;
        }

        // Si no se encontró el plan o el nombre está vacío, retornar null
        // El llamador debería usar un fallback como $"Plan {idPlan}"
        return null;
    }

    /// <summary>
    /// Obtiene el nombre de una zona desde el diccionario
    /// </summary>
    public static string? ObtenerNombreZona(Guid idJerarquiaZona, Dictionary<Guid, string> nombresZonasDict)
    {
        return ObtenerValorDesdeDiccionario(idJerarquiaZona, nombresZonasDict, key => key != Guid.Empty);
    }

    /// <summary>
    /// Obtiene el nombre de un lugar desde el diccionario
    /// </summary>
    public static string? ObtenerNombreLugar(Guid idLugar, Dictionary<Guid, string> nombresLugaresDict)
    {
        return ObtenerValorDesdeDiccionario(idLugar, nombresLugaresDict, key => key != Guid.Empty);
    }
}
