namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

/// <summary>
/// Puerto de salida para llamar a la API/Function de resumen de incentivos.
/// </summary>
public interface IResumenIncentivosFunctionCliente
{
    /// <summary>
    /// Obtiene el resumen de datos (ventas, etc.) desde la API/Function.
    /// Si <paramref name="tipoApi"/> es query/mutation y <paramref name="queryGraphQL"/> está definida,
    /// se llama al endpoint GraphQL con esa query y variables construidas dinámicamente desde <paramref name="contexto"/>.
    /// </summary>
    /// <param name="ruta">Ruta lógica (ej. api/resumen-incentivos); para GraphQL se usa la ruta del endpoint configurado</param>
    /// <param name="contexto">Contexto genérico de entrada (clave-valor); se usa para construir variables GraphQL o como body en POST JSON</param>
    /// <param name="parametrosEntrada">Nombres de parámetros de entrada (ej. idCompania, fechaInicio, fechaFin); usado para GraphQL</param>
    /// <param name="queryGraphQL">Query o mutation GraphQL (cuando tipoApi es query/mutation)</param>
    /// <param name="tipoApi">Tipo de API: query, mutation u otro</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de registros como diccionarios clave-valor</returns>
    Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> ObtenerResumenAsync(
        string ruta,
        IReadOnlyDictionary<string, object?> contexto,
        string? parametrosEntrada,
        string? queryGraphQL,
        string? tipoApi,
        CancellationToken cancellationToken = default);
}
