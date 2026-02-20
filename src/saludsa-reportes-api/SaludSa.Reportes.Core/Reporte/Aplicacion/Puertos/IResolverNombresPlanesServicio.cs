namespace Reportes.Aplicacion.Puertos;

/// <summary>
/// Puerto para resolver IDs de planes (IdPlanProducto) a nombres legibles.
/// Usa las tablas de Reportes (Fabric) que contienen IdPlanProducto y su nombre.
/// </summary>
public interface IResolverNombresPlanesServicio
{
    /// <summary>
    /// Resuelve una cadena de IDs de planes (ej. "41, 42, 52, 51") a sus nombres.
    /// Si el valor no parece ser IDs numéricos, se retorna sin cambios.
    /// </summary>
    /// <param name="planesValor">Valor del filtro (IDs separados por coma o "Todos").</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Nombres resueltos separados por coma, o el valor original si no se puede resolver.</returns>
    Task<string?> ResolverNombresPlanesAsync(
        string? planesValor,
        CancellationToken cancellationToken = default);
}
