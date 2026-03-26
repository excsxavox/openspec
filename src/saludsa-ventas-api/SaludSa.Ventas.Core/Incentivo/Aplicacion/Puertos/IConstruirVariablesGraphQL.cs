namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

/// <summary>
/// Puerto de salida para construir las variables de una operación GraphQL de forma dinámica
/// a partir de los nombres de parámetros esperados y un contexto genérico (diccionario clave-valor).
/// </summary>
public interface IConstruirVariablesGraphQL
{
    /// <summary>
    /// Construye el diccionario de variables para GraphQL a partir de los nombres de parámetros
    /// definidos en <paramref name="parametrosEntrada"/> (separados por coma) y los valores
    /// disponibles en <paramref name="contexto"/>.
    /// </summary>
    /// <param name="parametrosEntrada">Nombres de variables esperadas (ej. idCompania, fechaInicio, fechaFin, parametros)</param>
    /// <param name="contexto">Contexto genérico con los valores disponibles (claves según convención del llamador)</param>
    /// <returns>Diccionario nombre de variable → valor listo para enviar en la request GraphQL</returns>
    IReadOnlyDictionary<string, object?> ConstruirVariables(
        string parametrosEntrada,
        IReadOnlyDictionary<string, object?> contexto);
}
