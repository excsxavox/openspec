namespace Reportes.Aplicacion.Puertos;

/// <summary>
/// Proveedor de datos para un tipo de reporte específico
/// Encapsula la lógica de obtención de datos para cada tipo de reporte
/// </summary>
/// <typeparam name="TRequest">Tipo del request de filtros</typeparam>
/// <typeparam name="TItem">Tipo de los items de datos</typeparam>
public interface IReporteDataProvider<TRequest, TItem>
{
    /// <summary>
    /// Nombre del reporte
    /// </summary>
    string NombreReporte { get; }

    /// <summary>
    /// Obtiene los datos del reporte según los filtros proporcionados
    /// </summary>
    /// <param name="request">Filtros de la consulta</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de items del reporte</returns>
    Task<List<TItem>> ObtenerDatosAsync(TRequest request, CancellationToken cancellationToken = default);
}


