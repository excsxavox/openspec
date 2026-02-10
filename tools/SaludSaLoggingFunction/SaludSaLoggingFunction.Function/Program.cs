using Azure.Extensions.AspNetCore.Configuration.Secrets;
using Azure.Identity;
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
        config.AddEnvironmentVariables();
        if (context.HostingEnvironment.IsDevelopment())
        {
            config.AddJsonFile("local.settings.json", optional: true, reloadOnChange: true);
        }

        var vaultUri = config.Build()["KeyVault:VaultUri"];
        if (!string.IsNullOrWhiteSpace(vaultUri))
        {
            try
            {
                var credential = new DefaultAzureCredential();
                config.AddAzureKeyVault(new Uri(vaultUri), credential);
                var tempConfig = config.Build();
                var serviceBusConnection = tempConfig["ServiceBus:Auditoria:ConnectionString"];
                if (!string.IsNullOrWhiteSpace(serviceBusConnection))
                {
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        { "ServiceBusConnection", serviceBusConnection }
                    });
                }
            }
            catch
            {
                // Key Vault opcional al arrancar; Table Storage y Service Bus pueden venir de local.settings
            }
        }
    })
    .ConfigureServices((context, services) =>
    {
        var configuration = context.Configuration;
        var keyVaultUri = configuration["KeyVault:VaultUri"] 
            ?? throw new InvalidOperationException("KeyVault:VaultUri no configurado.");
        var storageSecretName = configuration["KeyVault:StorageSecretName"] 
            ?? throw new InvalidOperationException("KeyVault:StorageSecretName no configurado.");
        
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
            var logger = sp.GetRequiredService<ILogger<ProcesarLogUseCase>>();
            return new ProcesarLogUseCase(telemetryClient, tableStorage, configuration, logger);
        });
        
        // 4. Funciones
        services.AddScoped<FnLoggingProcesar>();
        services.AddScoped<FnLoggingProcesarServiceBus>();
    })
    .Build();

host.Run();

