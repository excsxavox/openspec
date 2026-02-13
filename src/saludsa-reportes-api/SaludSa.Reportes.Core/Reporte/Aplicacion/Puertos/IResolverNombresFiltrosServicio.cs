namespace Reportes.Aplicacion.Puertos;

/// <summary>
/// Servicio que resuelve IDs de filtros a nombres legibles.
/// Usa la tabla Lugares (IdAffinity) vía gRPC de Usuarios.
/// </summary>
public interface IResolverNombresFiltrosServicio
{
    /// <summary>
    /// Resuelve los IDs de filtros de zonificación (region, zona, agencia) a sus nombres.
    /// Los IDs coinciden con IdAffinity en la tabla Lugares.
    /// </summary>
    /// <param name="filtrosZonificacion">Diccionario de (nombreFiltro, idComoString) ej: ("region", "144"), ("agencia", "650").</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Diccionario de (nombreFiltro, nombreResuelto) con los nombres encontrados; si no se encuentra, se usa el ID original.</returns>
    Task<IReadOnlyDictionary<string, string>> ResolverNombresZonificacionAsync(
        IReadOnlyDictionary<string, string> filtrosZonificacion,
        CancellationToken cancellationToken = default);
}
