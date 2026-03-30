using System.Collections.Concurrent;
using Azure;
using Azure.Data.Tables;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.LoggingFunction.Domain.Ports;

namespace SaludSa.LoggingFunction.Infrastructure.Adapters;

/// <summary>
/// Adaptador para Azure Table Storage.
/// Implementa ITableStoragePort usando Azure.Data.Tables.
/// Obtiene el connection string desde Key Vault mediante IServicioKeyVault (Compartido) de forma lazy en la primera operación.
/// </summary>
public class TableStorageAdapter : ITableStoragePort
{
    private readonly IServicioKeyVault _servicioKeyVault;
    private readonly string _secretName;
    private readonly ILogger<TableStorageAdapter>? _logger;
    private readonly int _maxReintentosKeyVault;
    private readonly int _delayMsEntreReintentos;
    private TableServiceClient? _tableServiceClient;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    /// <summary>Evita llamar CreateIfNotExists en cada upsert (genera tráfico y ruido en diagnósticos aunque la tabla exista).</summary>
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _semaforosAseguramientoPorTabla = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, byte> _tablasYaAseguradas = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Crea una instancia del adaptador. El connection string se obtiene de Key Vault (vía Compartido) de forma lazy en la primera operación.
    /// </summary>
    /// <param name="servicioKeyVault">Servicio de Key Vault de Compartido para obtener secretos</param>
    /// <param name="secretName">Nombre del secret que contiene el connection string (default: AzureWebJobsStorage)</param>
    /// <param name="maxReintentosKeyVault">Número máximo de reintentos al obtener el secret (desde KeyVault:MaxReintentos)</param>
    /// <param name="delayMsEntreReintentos">Milisegundos de espera entre reintentos (desde KeyVault:DelayMsEntreReintentos)</param>
    /// <param name="logger">Logger opcional</param>
    public TableStorageAdapter(
        IServicioKeyVault servicioKeyVault,
        string secretName,
        int maxReintentosKeyVault = 3,
        int delayMsEntreReintentos = 1000,
        ILogger<TableStorageAdapter>? logger = null)
    {
        _servicioKeyVault = servicioKeyVault ?? throw new ArgumentNullException(nameof(servicioKeyVault));
        _secretName = secretName ?? throw new ArgumentNullException(nameof(secretName));
        _maxReintentosKeyVault = maxReintentosKeyVault > 0 ? maxReintentosKeyVault : 3;
        _delayMsEntreReintentos = delayMsEntreReintentos >= 0 ? delayMsEntreReintentos : 1000;
        _logger = logger;
    }

    /// <summary>
    /// Asegura que el cliente de Table Storage esté inicializado (obtiene el secret vía IServicioKeyVault en la primera llamada).
    /// </summary>
    private async Task<TableServiceClient> ObtenerClienteAsync(CancellationToken cancellationToken)
    {
        if (_tableServiceClient != null)
        {
            return _tableServiceClient;
        }

        await _initLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_tableServiceClient != null)
            {
                return _tableServiceClient;
            }

            Exception? ultimaExcepcion = null;
            for (var intento = 1; intento <= _maxReintentosKeyVault; intento++)
            {
                try
                {
                    var connectionString = await _servicioKeyVault.ObtenerSecretoAsync(_secretName).ConfigureAwait(false);

                    if (string.IsNullOrEmpty(connectionString))
                    {
                        throw new InvalidOperationException(
                            $"El secret '{_secretName}' en Key Vault está vacío");
                    }

                    _tableServiceClient = new TableServiceClient(connectionString);
                    return _tableServiceClient;
                }
                catch (Exception ex) when (ex is not InvalidOperationException)
                {
                    ultimaExcepcion = ex;
                    if (_logger != null && _logger.IsEnabled(LogLevel.Warning))
                    {
                        _logger.LogWarning(ex, "Intento {Intento}/{Max} al obtener secret desde Key Vault falló. SecretName={SecretName}",
                            intento, _maxReintentosKeyVault, _secretName);
                    }

                    if (intento < _maxReintentosKeyVault && _delayMsEntreReintentos > 0)
                    {
                        await Task.Delay(_delayMsEntreReintentos, cancellationToken).ConfigureAwait(false);
                    }
                }
            }

            throw new InvalidOperationException(
                $"No se pudo obtener el secret '{_secretName}' desde Key Vault después de {_maxReintentosKeyVault} intentos. Ver excepción interna.",
                ultimaExcepcion);
        }
        finally
        {
            _initLock.Release();
        }
    }

    /// <summary>
    /// Garantiza una sola ejecución de <see cref="TableClient.CreateIfNotExistsAsync"/> por nombre de tabla en el ciclo de vida del adaptador.
    /// </summary>
    private async Task AsegurarTablaCreadaUnaVezAsync(string nombreTabla, TableClient clienteTabla, CancellationToken cancellationToken)
    {
        if (_tablasYaAseguradas.ContainsKey(nombreTabla))
        {
            return;
        }

        var semaforo = _semaforosAseguramientoPorTabla.GetOrAdd(nombreTabla, _ => new SemaphoreSlim(1, 1));
        await semaforo.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_tablasYaAseguradas.ContainsKey(nombreTabla))
            {
                return;
            }

            await clienteTabla.CreateIfNotExistsAsync(cancellationToken).ConfigureAwait(false);
            _tablasYaAseguradas.TryAdd(nombreTabla, 0);
        }
        finally
        {
            semaforo.Release();
        }
    }

    /// <inheritdoc />
    public async Task<bool> UpsertEntityAsync(string tableName, ITableEntity entity, CancellationToken cancellationToken = default)
    {
        var client = await ObtenerClienteAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            var tableClient = client.GetTableClient(tableName);
            await AsegurarTablaCreadaUnaVezAsync(tableName, tableClient, cancellationToken).ConfigureAwait(false);

            await tableClient.UpsertEntityAsync(entity, TableUpdateMode.Replace, cancellationToken);

            return true;
        }
        catch (RequestFailedException ex) when (ex.Status == 409)
        {
            var tableClient = client.GetTableClient(tableName);
            await tableClient.UpsertEntityAsync(entity, TableUpdateMode.Replace, cancellationToken);
            return true;
        }
        catch (Exception ex)
        {
            if (_logger != null && _logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al insertar/actualizar en Table Storage. Tabla={TableName}, PartitionKey={PartitionKey}, RowKey={RowKey}",
                    tableName, entity.PartitionKey, entity.RowKey);
            }

            throw new InvalidOperationException(
                $"Error al insertar/actualizar entidad en Table Storage. Tabla: {tableName}, PartitionKey: {entity.PartitionKey}, RowKey: {entity.RowKey}. Ver excepción interna para más detalles.", ex);
        }
    }
}
