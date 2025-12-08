using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.ApplicationInsights;
using Microsoft.Extensions.Logging;
using Azure.Identity;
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
        
        // ============================================
        // KEY VAULT - Cargar secrets si está configurado
        // ============================================
        var builtConfig = config.Build();
        var keyVaultUri = builtConfig["KeyVault:VaultUri"];
        
        if (!string.IsNullOrEmpty(keyVaultUri))
        {
            try
            {
                config.AddAzureKeyVault(
                    new Uri(keyVaultUri),
                    new DefaultAzureCredential());
                Console.WriteLine($"[KeyVault] Conectado exitosamente a: {keyVaultUri}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[KeyVault] Error al conectar: {ex.Message}");
                Console.WriteLine("[KeyVault] Continuando con configuración local.");
            }
        }
        else
        {
            Console.WriteLine("[KeyVault] VaultUri no configurado. Usando configuración local.");
        }
    })
    .ConfigureServices((context, services) =>
    {
        var configuration = context.Configuration;
        
        // 1. Application Insights
        services.AddApplicationInsightsTelemetryWorkerService();
        services.AddSingleton<TelemetryClient>();
        
        // 2. Table Storage Adapter
        services.AddSingleton<ITableStoragePort>(sp =>
        {
            var logger = sp.GetService<ILogger<TableStorageAdapter>>();
            return new TableStorageAdapter(configuration, logger);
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

