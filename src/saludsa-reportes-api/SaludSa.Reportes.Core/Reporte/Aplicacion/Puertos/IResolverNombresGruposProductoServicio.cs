namespace Reportes.Aplicacion.Puertos;

/// <summary>
/// Puerto para resolver IDs de grupos de producto a nombres legibles.
/// Usa las tablas de Reportes (Fabric) que contienen IdGrupoProducto y su nombre.
/// </summary>
public interface IResolverNombresGruposProductoServicio
{
    /// <summary>
    /// Resuelve una cadena de IDs de grupos de producto (ej. "13, 3, 39, 46") a sus nombres.
    /// Si el valor no parece ser códigos numéricos, se retorna sin cambios.
    /// </summary>
    /// <param name="grupoProductosValor">Valor del filtro (IDs separados por coma o "Todos").</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Nombres resueltos separados por coma, o el valor original si no se puede resolver.</returns>
    Task<string?> ResolverNombresGruposProductoAsync(
        string? grupoProductosValor,
        CancellationToken cancellationToken = default);
}
