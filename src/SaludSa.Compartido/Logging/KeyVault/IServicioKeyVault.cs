namespace SaludSa.Compartido.Logging.KeyVault;

/// <summary>
/// Servicio para obtener secretos de Azure Key Vault.
/// Permite acceder a secretos configurados de forma centralizada sin copiar código entre microservicios.
/// </summary>
public interface IServicioKeyVault
{
    /// <summary>
    /// Obtiene el valor de un secreto por su nombre
    /// </summary>
    /// <param name="nombreSecreto">Nombre del secreto en Key Vault</param>
    /// <returns>El valor del secreto</returns>
    /// <exception cref="KeyNotFoundException">Si el secreto no existe</exception>
    Task<string> ObtenerSecretoAsync(string nombreSecreto);

    /// <summary>
    /// Obtiene el valor de un secreto por su nombre, retornando null si no existe
    /// </summary>
    /// <param name="nombreSecreto">Nombre del secreto en Key Vault</param>
    /// <returns>El valor del secreto o null si no existe</returns>
    Task<string?> ObtenerSecretoONuloAsync(string nombreSecreto);

    /// <summary>
    /// Obtiene múltiples secretos de forma eficiente
    /// </summary>
    /// <param name="nombresSecretos">Nombres de los secretos a obtener</param>
    /// <returns>Diccionario con nombre-valor de los secretos encontrados</returns>
    Task<IDictionary<string, string>> ObtenerSecretosAsync(IEnumerable<string> nombresSecretos);

    /// <summary>
    /// Verifica si un secreto existe en el Key Vault
    /// </summary>
    /// <param name="nombreSecreto">Nombre del secreto</param>
    /// <returns>True si existe, false en caso contrario</returns>
    Task<bool> ExisteSecretoAsync(string nombreSecreto);

    /// <summary>
    /// Lista todos los secretos disponibles en Key Vault (solo nombres)
    /// </summary>
    /// <returns>Lista de nombres de secretos</returns>
    Task<IEnumerable<string>> ListarSecretosAsync();

    /// <summary>
    /// Crea o actualiza un secreto en Key Vault
    /// </summary>
    /// <param name="nombreSecreto">Nombre del secreto</param>
    /// <param name="valor">Valor del secreto</param>
    /// <returns>True si se creó/actualizó exitosamente</returns>
    Task<bool> EstablecerSecretoAsync(string nombreSecreto, string valor);

    /// <summary>
    /// Elimina un secreto de Key Vault
    /// </summary>
    /// <param name="nombreSecreto">Nombre del secreto</param>
    /// <returns>True si se eliminó exitosamente</returns>
    Task<bool> EliminarSecretoAsync(string nombreSecreto);
}

