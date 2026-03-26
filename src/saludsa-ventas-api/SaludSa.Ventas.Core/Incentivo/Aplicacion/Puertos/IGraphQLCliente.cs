namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

/// <summary>
/// Puerto de salida para ejecutar operaciones GraphQL de forma genérica.
/// </summary>
public interface IGraphQLCliente
{
    /// <summary>
    /// Ejecuta una operación GraphQL (query o mutation) y devuelve la respuesta JSON en crudo.
    /// </summary>
    /// <param name="rutaRelativa">Ruta relativa del endpoint GraphQL (ej. api/graphql)</param>
    /// <param name="query">Texto de la query o mutation GraphQL</param>
    /// <param name="variables">Variables a enviar (nombre → valor)</param>
    /// <param name="operationName">Nombre de la operación (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Contenido JSON de la respuesta HTTP</returns>
    Task<string> EjecutarAsync(
        string rutaRelativa,
        string query,
        IReadOnlyDictionary<string, object?> variables,
        string? operationName,
        CancellationToken cancellationToken = default);
}
