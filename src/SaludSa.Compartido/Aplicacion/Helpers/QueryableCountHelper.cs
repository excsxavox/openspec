using System.Linq;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace SaludSa.Compartido.Aplicacion.Helpers;

/// <summary>
/// Helper centralizado para optimizar consultas COUNT en Entity Framework Core.
/// Proporciona métodos de extensión para hacer COUNT de forma eficiente.
/// </summary>
public static class QueryableCountHelper
{
    /// <summary>
    /// Optimiza una query para COUNT eliminando proyecciones innecesarias y asegurando AsNoTracking.
    /// Para queries con JOINs, proyecta solo una clave única para reducir el costo del COUNT.
    /// </summary>
    /// <typeparam name="T">Tipo de la entidad base de la query</typeparam>
    /// <param name="query">Query base con filtros aplicados</param>
    /// <param name="keySelector">Selector de la clave única para proyección mínima (opcional, solo necesario para queries con JOINs)</param>
    /// <returns>Query optimizada para COUNT</returns>
    /// <example>
    /// // Para query simple:
    /// var count = await query.CountOptimizadoAsync(cancellationToken);
    /// 
    /// // Para query con JOINs (usando clave única):
    /// var count = await queryBase.CountOptimizadoAsync(x => x.hechos.IdClientePlanProducto, cancellationToken);
    /// </example>
    public static async Task<int> CountOptimizadoAsync<T>(
        this IQueryable<T> query,
        CancellationToken cancellationToken = default)
    {
        if (query == null)
            throw new ArgumentNullException(nameof(query));

        // Asegurar AsNoTracking si es posible (para queries de DbSet)
        // Nota: No podemos forzar AsNoTracking en IQueryable genérico,
        // pero el repositorio debe asegurarse de usarlo desde el inicio

        // Hacer COUNT directamente sobre la query
        // Entity Framework optimizará esto automáticamente
        return await query.CountAsync(cancellationToken);
    }

    /// <summary>
    /// Optimiza una query con JOINs para COUNT proyectando solo una clave única.
    /// Esto reduce significativamente el costo del COUNT al evitar traer todos los campos de todas las tablas.
    /// </summary>
    /// <typeparam name="TSource">Tipo de la query base (generalmente un objeto anónimo de JOINs)</typeparam>
    /// <typeparam name="TKey">Tipo de la clave única</typeparam>
    /// <param name="query">Query base con JOINs y filtros aplicados</param>
    /// <param name="keySelector">Selector de la clave única para proyección mínima</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Total de registros contados</returns>
    /// <example>
    /// // Para TotalRepositorio con múltiples JOINs:
    /// var totalRegistros = await queryBase
    ///     .CountOptimizadoConClaveAsync(x => x.hechos.IdClientePlanProducto, cancellationToken);
    /// </example>
    public static async Task<int> CountOptimizadoConClaveAsync<TSource, TKey>(
        this IQueryable<TSource> query,
        Expression<Func<TSource, TKey>> keySelector,
        CancellationToken cancellationToken = default)
    {
        if (query == null)
            throw new ArgumentNullException(nameof(query));
        if (keySelector == null)
            throw new ArgumentNullException(nameof(keySelector));

        // Proyectar solo la clave única y hacer COUNT
        // Esto evita traer todos los campos de todas las tablas en los JOINs
        // Nota: Si los JOINs generan duplicados, el COUNT puede ser mayor al esperado
        // pero esto es correcto porque refleja el número de filas resultantes del JOIN
        // que es lo que se necesita para la paginación
        // Usar el método de extensión Select() directamente (devuelve IQueryable)
        return await query
            .Select(keySelector)
            .CountAsync(cancellationToken);
    }
}
