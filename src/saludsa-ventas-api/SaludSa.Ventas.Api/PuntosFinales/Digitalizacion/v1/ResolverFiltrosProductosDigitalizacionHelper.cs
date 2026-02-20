using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

namespace SaludSa.Ventas.Api.PuntosFinales.Digitalizacion.v1;

/// <summary>
/// Helper para resolver valores de grupo de producto, producto y plan desde CodigoAffinity o GUID
/// usando el catálogo, siguiendo el patrón de Reportes exportar para filtros de productos.
/// </summary>
public static class ResolverFiltrosProductosDigitalizacionHelper
{
    /// <summary>
    /// Código del catálogo para grupos de producto en [Sistema].[CatalogoDetalles].
    /// </summary>
    private const string CodigoCatalogoGruposProducto = "GRUPOS_PRODUCTO";

    /// <summary>
    /// Código del catálogo para productos en [Sistema].[CatalogoDetalles].
    /// </summary>
    private const string CodigoCatalogoProductos = "PRODUCTOS";

    /// <summary>
    /// Código del catálogo para planes en [Sistema].[CatalogoDetalles].
    /// </summary>
    private const string CodigoCatalogoPlanes = "PLANES";

    /// <summary>
    /// Resuelve un valor de grupo de producto (int, CodigoAffinity o GUID) al IdGrupoProducto (int) para filtrado.
    /// </summary>
    /// <param name="valor">Valor enviado por el front: int, CodigoAffinity (ej. "13") o GUID de catálogo.</param>
    /// <param name="servicio">Servicio de conversión de códigos Affinity.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>ID numérico del grupo de producto o null si no se pudo resolver.</returns>
    public static async Task<int?> ResolverIdGrupoProductoAsync(
        object? valor,
        IConversionCodigosAffinityServicio servicio,
        CancellationToken cancellationToken)
    {
        return await ResolverValorProductoPlanoAsync(valor, servicio, CodigoCatalogoGruposProducto, cancellationToken);
    }

    /// <summary>
    /// Resuelve un valor de producto (int, CodigoAffinity o GUID) al IdProducto (int) para filtrado.
    /// </summary>
    public static async Task<int?> ResolverIdProductoAsync(
        object? valor,
        IConversionCodigosAffinityServicio servicio,
        CancellationToken cancellationToken)
    {
        return await ResolverValorProductoPlanoAsync(valor, servicio, CodigoCatalogoProductos, cancellationToken);
    }

    /// <summary>
    /// Resuelve un valor de plan (int, CodigoAffinity o GUID) al IdPlan (int) para filtrado.
    /// </summary>
    public static async Task<int?> ResolverIdPlanAsync(
        object? valor,
        IConversionCodigosAffinityServicio servicio,
        CancellationToken cancellationToken)
    {
        return await ResolverValorProductoPlanoAsync(valor, servicio, CodigoCatalogoPlanes, cancellationToken);
    }

    /// <summary>
    /// Resuelve una lista de valores de grupo de producto a IdsGrupoProducto (lista de int).
    /// </summary>
    public static async Task<List<int>> ResolverIdsGrupoProductoAsync(
        IEnumerable<object?>? valores,
        IConversionCodigosAffinityServicio servicio,
        CancellationToken cancellationToken)
    {
        return await ResolverValoresProductoPlanoAsync(valores, servicio, CodigoCatalogoGruposProducto, cancellationToken);
    }

    /// <summary>
    /// Resuelve una lista de valores de producto a IdsProducto (lista de int).
    /// </summary>
    public static async Task<List<int>> ResolverIdsProductoAsync(
        IEnumerable<object?>? valores,
        IConversionCodigosAffinityServicio servicio,
        CancellationToken cancellationToken)
    {
        return await ResolverValoresProductoPlanoAsync(valores, servicio, CodigoCatalogoProductos, cancellationToken);
    }

    /// <summary>
    /// Resuelve una lista de valores de plan a IdsPlan (lista de int).
    /// </summary>
    public static async Task<List<int>> ResolverIdsPlanAsync(
        IEnumerable<object?>? valores,
        IConversionCodigosAffinityServicio servicio,
        CancellationToken cancellationToken)
    {
        return await ResolverValoresProductoPlanoAsync(valores, servicio, CodigoCatalogoPlanes, cancellationToken);
    }

    /// <summary>
    /// Resuelve un valor genérico: int directo, string numérico (CodigoAffinity) o GUID vía catálogo.
    /// </summary>
    private static async Task<int?> ResolverValorProductoPlanoAsync(
        object? valor,
        IConversionCodigosAffinityServicio servicio,
        string codigoCatalogo,
        CancellationToken cancellationToken)
    {
        if (valor == null)
            return null;

        // Si ya es int válido, usar directamente
        if (valor is int intVal && intVal > 0)
            return intVal;

        var str = valor.ToString()?.Trim();
        if (string.IsNullOrWhiteSpace(str))
            return null;

        // Intentar parsear como número (CodigoAffinity suele ser el id numérico como string)
        if (int.TryParse(str, out var parsed) && parsed > 0)
            return parsed;

        // Si es GUID, resolver vía catálogo para obtener CodigoAffinity
        if (Guid.TryParse(str, out var guid) && guid != Guid.Empty)
        {
            var codigoAffinity = await servicio.ObtenerCodigoAffinityDesdeGuidAsync(guid, codigoCatalogo, cancellationToken);
            if (!string.IsNullOrWhiteSpace(codigoAffinity) && int.TryParse(codigoAffinity, out var id) && id > 0)
                return id;
        }

        return null;
    }

    /// <summary>
    /// Resuelve una lista de valores a IDs numéricos (int). Cada valor puede ser int, string numérico o GUID.
    /// </summary>
    private static async Task<List<int>> ResolverValoresProductoPlanoAsync(
        IEnumerable<object?>? valores,
        IConversionCodigosAffinityServicio servicio,
        string codigoCatalogo,
        CancellationToken cancellationToken)
    {
        var resultado = new HashSet<int>();
        if (valores == null)
            return resultado.ToList();

        foreach (var valor in valores)
        {
            var id = await ResolverValorProductoPlanoAsync(valor, servicio, codigoCatalogo, cancellationToken);
            if (id.HasValue && id.Value > 0)
                resultado.Add(id.Value);
        }

        return resultado.ToList();
    }
}
