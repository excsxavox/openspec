using Azure;
using Azure.Data.Tables;
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Microsoft.Extensions.Logging;
using SaludSa.LoggingFunction.Domain.Ports;

namespace SaludSa.LoggingFunction.Infrastructure.Adapters;

/// <summary>
/// Adaptador para Azure Table Storage.
/// Implementa ITableStoragePort usando Azure.Data.Tables.
/// Obtiene el connection string directamente desde Azure Key Vault.
/// </summary>
public class TableStorageAdapter : ITableStoragePort
{
    private readonly TableServiceClient _tableServiceClient;
    private readonly ILogger<TableStorageAdapter>? _logger;

    /// <summary>
    /// Crea una instancia del adaptador usando Key Vault para obtener el connection string.
    /// </summary>
    /// <param name="keyVaultUri">URI del Key Vault (ej: https://kv-saludsa-dev.vault.azure.net/)</param>
    /// <param name="secretName">Nombre del secret que contiene el connection string (default: AzureWebJobsStorage)</param>
    /// <param name="logger">Logger opcional</param>
    public TableStorageAdapter(
        string keyVaultUri, 
        string secretName ,
        ILogger<TableStorageAdapter>? logger = null)
    {
        _logger = logger;
        
        if (string.IsNullOrEmpty(keyVaultUri))
        {
            throw new ArgumentNullException(nameof(keyVaultUri), 
                "KeyVault URI es requerido. Configure 'KeyVault:VaultUri'");
        }

        try
        {
            // Conectar a Key Vault usando DefaultAzureCredential
            var secretClient = new SecretClient(
                new Uri(keyVaultUri), 
                new DefaultAzureCredential());
            
            // Obtener el secret del connection string
            KeyVaultSecret secret = secretClient.GetSecret(secretName);
            var connectionString = secret.Value;
            
            if (string.IsNullOrEmpty(connectionString))
            {
                throw new InvalidOperationException(
                    $"El secret '{secretName}' en Key Vault está vacío");
            }
            
            _tableServiceClient = new TableServiceClient(connectionString);
            _logger?.LogInformation("[TableStorage] Conectado usando Key Vault secret: {SecretName}", secretName);
        }
        catch (Exception ex) when (ex is not ArgumentNullException && ex is not InvalidOperationException)
        {
            _logger?.LogError(ex, "[TableStorage] Error al obtener secret desde Key Vault");
            throw new InvalidOperationException(
                $"No se pudo obtener el secret '{secretName}' desde Key Vault: {ex.Message}", ex);
        }
    }

    public async Task<bool> UpsertEntityAsync(string tableName, ITableEntity entity, CancellationToken cancellationToken = default)
    {
        try
        {
            // Obtener o crear la tabla
            var tableClient = _tableServiceClient.GetTableClient(tableName);
            await tableClient.CreateIfNotExistsAsync(cancellationToken: cancellationToken);

            // Insertar o actualizar entidad
            await tableClient.UpsertEntityAsync(entity, TableUpdateMode.Replace, cancellationToken);
            
            return true;
        }
        catch (RequestFailedException ex) when (ex.Status == 409)
        {
            _logger?.LogWarning(ex, "Entidad con PartitionKey '{PartitionKey}' y RowKey '{RowKey}' ya existe en la tabla '{TableName}'. Se actualizará.", 
                entity.PartitionKey, entity.RowKey, tableName);
            
            // Intentar actualizar
            var tableClient = _tableServiceClient.GetTableClient(tableName);
            await tableClient.UpsertEntityAsync(entity, TableUpdateMode.Replace, cancellationToken);
            return true;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error al insertar/actualizar entidad en Table Storage. Tabla: {TableName}, PartitionKey: {PartitionKey}, RowKey: {RowKey}", 
                tableName, entity.PartitionKey, entity.RowKey);
            throw new InvalidOperationException(
                $"Error al insertar/actualizar entidad en Table Storage. Tabla: {tableName}, PartitionKey: {entity.PartitionKey}, RowKey: {entity.RowKey}. Ver excepción interna para más detalles.", ex);
        }
    }
}
