using Azure.Storage.Blobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaludSa.BlobStorage.Infraestructura.Repositorios;
using SaludSa.BlobStorage.Nucleo.BlobStorage.Dominio.Repositorios;
using SaludSa.Compartido.Logging.KeyVault;

namespace SaludSa.BlobStorage.Infraestructura;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa de Infraestructura
    /// </summary>
    public static IServiceCollection AgregarInfraestructuraBlobStorage(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Azure Blob Storage Client
        // En desarrollo local: intenta usar cadena de conexión directa desde appsettings.json
        // En producción: usa Key Vault
        services.AddSingleton<BlobServiceClient>(sp =>
        {
            // Primero intentar obtener la cadena de conexión directamente (desarrollo local)
            var connectionStringLocal = configuration["AzureStorage:BlobStorage:ConnectionString"];
            
            if (!string.IsNullOrWhiteSpace(connectionStringLocal))
            {
                return new BlobServiceClient(connectionStringLocal);
            }

            // Si no hay cadena local, intentar obtener desde Key Vault
            try
            {
                var keyVault = sp.GetRequiredService<IServicioKeyVault>();
                var secretName = configuration["KeyVault:BlobStorageConnectionSecretName"]
                    ?? throw new InvalidOperationException(
                        "KeyVault:BlobStorageConnectionSecretName no está configurado. " +
                        "Agrega esta configuración en appsettings.json o Key Vault");
                
                var connectionString = keyVault.ObtenerSecretoAsync(secretName)
                    .GetAwaiter().GetResult();

                if (string.IsNullOrWhiteSpace(connectionString))
                {
                    throw new InvalidOperationException(
                        $"No se encontró el secreto '{secretName}' en Key Vault o está vacío. " +
                        "Verifica que el Key Vault esté configurado correctamente o agrega 'AzureStorage:BlobStorage:ConnectionString' en appsettings.json para desarrollo local.");
                }

                return new BlobServiceClient(connectionString);
            }
            catch (Exception ex) when (ex is KeyNotFoundException || ex is Azure.RequestFailedException)
            {
                throw new InvalidOperationException(
                    $"No se pudo obtener la cadena de conexión de Blob Storage. " +
                    $"Para desarrollo local, agrega 'AzureStorage:BlobStorage:ConnectionString' en appsettings.json. " +
                    $"Error: {ex.Message}", ex);
            }
        });

        // Repositorio
        services.AddScoped<IBlobStorageRepositorio, BlobStorageRepositorio>();

        return services;
    }
}
