using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.ApplicationInsights;
using Microsoft.Extensions.Logging;
using SaludSa.LoggingFunction.Application.UseCases;
using SaludSa.LoggingFunction.Domain.Ports;
using SaludSa.LoggingFunction.Infrastructure.Adapters;
using SaludSa.LoggingFunction.Function;

var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureAppConfiguration((context, config) =>
    {
        // Agregar configuración desde variables de entorno y local.settings.json
        config.AddEnvironmentVariables();
        if (context.HostingEnvironment.IsDevelopment())
        {
            config.AddJsonFile("local.settings.json", optional: true, reloadOnChange: true);
        }
        // Key Vault se accede directamente desde TableStorageAdapter
    })
    .ConfigureServices((context, services) =>
    {
        var configuration = context.Configuration;
        var keyVaultUri = configuration["KeyVault:VaultUri"] 
            ?? throw new InvalidOperationException("KeyVault:VaultUri no configurado. Agregue en configuración o Key Vault.");
        var storageSecretName = configuration["KeyVault:StorageSecretName"] 
            ?? throw new InvalidOperationException("KeyVault:StorageSecretName no configurado. Agregue en configuración (ej: 'AzureWebJobsStorage').");
        
        // 1. Application Insights
        services.AddApplicationInsightsTelemetryWorkerService();
        services.AddSingleton<TelemetryClient>();
        
        // 2. Table Storage Adapter - usa Key Vault directamente
        services.AddSingleton<ITableStoragePort>(sp =>
        {
            var logger = sp.GetService<ILogger<TableStorageAdapter>>();
            return new TableStorageAdapter(keyVaultUri, storageSecretName, logger);
        });
        
        // 3. Casos de uso
        services.AddScoped<ProcesarLogUseCase>(sp =>
        {
            var telemetryClient = sp.GetRequiredService<TelemetryClient>();
            var tableStorage = sp.GetService<ITableStoragePort>();
            var logger = sp.GetService<ILogger<ProcesarLogUseCase>>();
            return new ProcesarLogUseCase(telemetryClient, tableStorage, configuration, logger);
        });
        
        // 4. Funciones
        services.AddScoped<FnLoggingProcesar>();
    })
    .Build();

host.Run();

