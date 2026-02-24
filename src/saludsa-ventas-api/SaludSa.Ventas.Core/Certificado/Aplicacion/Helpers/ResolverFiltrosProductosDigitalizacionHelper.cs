using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper para resolver valores de grupo de producto, producto y plan (códigos Affinity o GUID de catálogo)
/// a IDs numéricos usados en filtros de ventas. Utilizado por el caso de uso de consulta de digitalización en Core.
/// Cada valor puede ser: int, string numérico (CodigoAffinity) o GUID resuelto vía <see cref="IConversionCodigosAffinityServicio"/>.
/// </summary>
public static class ResolverFiltrosProductosDigitalizacionHelper
{
    private const string CodigoCatalogoGruposProducto = "GRUPOS_PRODUCTO";
    private const string CodigoCatalogoProductos = "PRODUCTOS";
    private const string CodigoCatalogoPlanes = "PLANES";

    /// <summary>
    /// Resuelve una lista de valores de grupo de producto (int, CodigoAffinity o GUID) a IdsGrupoProducto (lista de int sin duplicados).
    /// </summary>
    /// <param name="valores">Valores enviados por el front (códigos o GUIDs)</param>
    /// <param name="servicio">Servicio de conversión de códigos Affinity</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de IDs numéricos de grupo de producto</returns>
    public static async Task<List<int>> ResolverIdsGrupoProductoAsync(
        IEnumerable<object?>? valores,
        IConversionCodigosAffinityServicio servicio,
        CancellationToken cancellationToken)
    {
        return await ResolverValoresProductoPlanoAsync(valores, servicio, CodigoCatalogoGruposProducto, cancellationToken);
    }

    /// <summary>
    /// Resuelve una lista de valores de producto (int, CodigoAffinity o GUID) a IdsProducto (lista de int sin duplicados).
    /// </summary>
    /// <param name="valores">Valores enviados por el front</param>
    /// <param name="servicio">Servicio de conversión de códigos Affinity</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de IDs numéricos de producto</returns>
    public static async Task<List<int>> ResolverIdsProductoAsync(
        IEnumerable<object?>? valores,
        IConversionCodigosAffinityServicio servicio,
        CancellationToken cancellationToken)
    {
        return await ResolverValoresProductoPlanoAsync(valores, servicio, CodigoCatalogoProductos, cancellationToken);
    }

    /// <summary>
    /// Resuelve una lista de valores de plan (int, CodigoAffinity o GUID) a IdsPlan (lista de int sin duplicados).
    /// </summary>
    /// <param name="valores">Valores enviados por el front</param>
    /// <param name="servicio">Servicio de conversión de códigos Affinity</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de IDs numéricos de plan</returns>
    public static async Task<List<int>> ResolverIdsPlanAsync(
        IEnumerable<object?>? valores,
        IConversionCodigosAffinityServicio servicio,
        CancellationToken cancellationToken)
    {
        return await ResolverValoresProductoPlanoAsync(valores, servicio, CodigoCatalogoPlanes, cancellationToken);
    }

    private static async Task<int?> ResolverValorProductoPlanoAsync(
        object? valor,
        IConversionCodigosAffinityServicio servicio,
        string codigoCatalogo,
        CancellationToken cancellationToken)
    {
        if (valor == null)
            return null;

        if (valor is int intVal && intVal > 0)
            return intVal;

        var str = valor.ToString()?.Trim();
        if (string.IsNullOrWhiteSpace(str))
            return null;

        if (int.TryParse(str, out var parsed) && parsed > 0)
            return parsed;

        if (Guid.TryParse(str, out var guid) && guid != Guid.Empty)
        {
            var codigoAffinity = await servicio.ObtenerCodigoAffinityDesdeGuidAsync(guid, codigoCatalogo, cancellationToken);
            if (!string.IsNullOrWhiteSpace(codigoAffinity) && int.TryParse(codigoAffinity, out var id) && id > 0)
                return id;
        }

        return null;
    }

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
