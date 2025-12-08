using Azure.Data.Tables;

namespace SaludSa.LoggingFunction.Domain.Ports;

/// <summary>
/// Puerto para interactuar con Azure Table Storage.
/// Permite diferentes implementaciones sin acoplar el código a una tecnología específica.
/// </summary>
public interface ITableStoragePort
{
    /// <summary>
    /// Inserta o actualiza una entidad en Table Storage.
    /// </summary>
    /// <param name="tableName">Nombre de la tabla</param>
    /// <param name="entity">Entidad a insertar/actualizar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>True si se insertó/actualizó correctamente</returns>
    Task<bool> UpsertEntityAsync(string tableName, ITableEntity entity, CancellationToken cancellationToken = default);
}


