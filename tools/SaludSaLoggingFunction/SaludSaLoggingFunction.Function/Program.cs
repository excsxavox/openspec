using Azure.Extensions.AspNetCore.Configuration.Secrets;
using Azure.Identity;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.ApplicationInsights;
using Microsoft.Extensions.Logging;
using SaludSa.LoggingFunction.Application.Ports;
using SaludSa.LoggingFunction.Application.Strategies;
using SaludSa.LoggingFunction.Application.UseCases;
using SaludSa.LoggingFunction.Domain.Ports;
using SaludSa.LoggingFunction.Infrastructure.Adapters;
using SaludSa.LoggingFunction.Function;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.EventGrid;
using SaludSa.Compartido.Logging.KeyVault;
using Microsoft.Extensions.Caching.Memory;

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
            }
            catch (Exception ex)
            {
                // Key Vault opcional al arrancar; Table Storage puede venir de local.settings
                Console.Error.WriteLine("Key Vault no disponible al arrancar: {0}", ex.Message);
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

        // 2. Key Vault (Compartido) - OpcionesKeyVault usa UrlKeyVault; en esta Function se expone como KeyVault:VaultUri
        services.AddMemoryCache();
        services.Configure<OpcionesKeyVault>(opciones =>
        {
            opciones.UrlKeyVault = configuration["KeyVault:VaultUri"] ?? string.Empty;
        });
        services.AddSingleton<ILoggerPort, NoOpLoggerPort>();
        services.AddSingleton<IServicioKeyVault, ServicioKeyVault>();

        // 3. Table Storage Adapter - obtiene connection string vía IServicioKeyVault (lazy, con reintentos configurables)
        var maxReintentos = int.TryParse(configuration["KeyVault:MaxReintentos"], out var mr) ? mr : 3;
        var delayMsReintentos = int.TryParse(configuration["KeyVault:DelayMsEntreReintentos"], out var dm) ? dm : 1000;
        services.AddSingleton<ITableStoragePort>(sp =>
        {
            var servicioKeyVault = sp.GetRequiredService<IServicioKeyVault>();
            var logger = sp.GetService<ILogger<TableStorageAdapter>>();
            return new TableStorageAdapter(servicioKeyVault, storageSecretName, maxReintentos, delayMsReintentos, logger);
        });
        
        // 4. Caso de uso de log/auditoría (puerto IProcesarLogUseCase)
        services.AddScoped<IProcesarLogUseCase, ProcesarLogUseCase>();

        // 5. Estrategias por tipo de evento (puerto IProcesarEventoLogStrategy)
        services.AddScoped<IProcesarEventoLogStrategy, LogOperacionalStrategy>();
        services.AddScoped<IProcesarEventoLogStrategy, AuditoriaReporteStrategy>();
        services.AddScoped<IProcesarEventoLogStrategy, AuditoriaCambioCriticoStrategy>();
        services.AddScoped<IProcesarEventoLogStrategy, AuditoriaApiExternaStrategy>();

        // 6. Caso de uso orquestador (puerto IProcesarEventoLogCasoDeUso)
        services.AddScoped<IProcesarEventoLogCasoDeUso, ProcesarEventoLogCasoDeUso>();

        // 7. Funciones (adaptador de entrada)
        services.AddScoped<FnLoggingProcesar>();
    })
    .Build();

host.Run();

