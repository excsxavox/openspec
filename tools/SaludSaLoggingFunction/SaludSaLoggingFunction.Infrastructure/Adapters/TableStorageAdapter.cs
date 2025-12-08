using Azure;
using Azure.Data.Tables;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaludSa.LoggingFunction.Domain.Ports;

namespace SaludSa.LoggingFunction.Infrastructure.Adapters;

/// <summary>
/// Adaptador para Azure Table Storage.
/// Implementa ITableStoragePort usando Azure.Data.Tables.
/// </summary>
public class TableStorageAdapter : ITableStoragePort
{
    private readonly TableServiceClient _tableServiceClient;
    private readonly ILogger<TableStorageAdapter>? _logger;

    public TableStorageAdapter(IConfiguration configuration, ILogger<TableStorageAdapter>? logger = null)
    {
        _logger = logger;
        
        // Obtener connection string del Storage Account
        var connectionString = configuration["AzureWebJobsStorage"] 
            ?? throw new InvalidOperationException("AzureWebJobsStorage no configurado");
        
        _tableServiceClient = new TableServiceClient(connectionString);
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


