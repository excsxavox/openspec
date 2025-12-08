using Azure;
using Azure.Data.Tables;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaludSa.LoggingFunction.Domain.Ports;

namespace SaludSa.LoggingFunction.Infrastructure.Adapters;

/// <summary>
/// Adaptador para Azure Table Storage.
/// Implementa ITableStoragePort usando Azure.Data.Tables.
/// Soporta configuración desde Key Vault o variables de entorno.
/// </summary>
public class TableStorageAdapter : ITableStoragePort
{
    private readonly TableServiceClient _tableServiceClient;
    private readonly ILogger<TableStorageAdapter>? _logger;

    public TableStorageAdapter(IConfiguration configuration, ILogger<TableStorageAdapter>? logger = null)
    {
        _logger = logger;
        
        // Obtener connection string del Storage Account
        // Buscar en múltiples ubicaciones (Key Vault usa -- en lugar de :)
        var connectionString = configuration["AzureWebJobsStorage"]           // Variable de entorno / local.settings
            ?? configuration["AzureWebJobsStorage"]                            // Key Vault con nombre simple
            ?? configuration["ConnectionStrings:AzureWebJobsStorage"]          // Formato ConnectionStrings
            ?? configuration["Values:AzureWebJobsStorage"];                    // Formato local.settings.json
        
        if (string.IsNullOrEmpty(connectionString))
        {
            throw new InvalidOperationException(
                "AzureWebJobsStorage no configurado. " +
                "Configure en Key Vault como 'AzureWebJobsStorage' o en local.settings.json");
        }
        
        _tableServiceClient = new TableServiceClient(connectionString);
        _logger?.LogInformation("[TableStorage] Conectado exitosamente a Table Storage");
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
            throw;
        }
    }
}

