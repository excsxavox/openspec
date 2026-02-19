namespace Reportes.Aplicacion.Puertos;

/// <summary>
/// Puerto para resolver IDs de productos a nombres legibles.
/// Usa las tablas de Reportes (Fabric) que contienen IdProducto y su nombre.
/// </summary>
public interface IResolverNombresProductosServicio
{
    /// <summary>
    /// Resuelve una cadena de IDs de productos (ej. "3, 56, 16, 69") a sus nombres.
    /// Si el valor no parece ser códigos numéricos, se retorna sin cambios.
    /// </summary>
    /// <param name="productosValor">Valor del filtro (IDs separados por coma o "Todos").</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Nombres resueltos separados por coma, o el valor original si no se puede resolver.</returns>
    Task<string?> ResolverNombresProductosAsync(
        string? productosValor,
        CancellationToken cancellationToken = default);
}
