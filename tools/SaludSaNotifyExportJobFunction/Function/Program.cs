using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SaludSa.NotifyExportJobFunction.Application.UseCases;
using SaludSa.NotifyExportJobFunction.Domain.Ports;
using SaludSa.NotifyExportJobFunction.Infrastructure.Adapter;
using SaludSa.NotifyExportJobFunction.Function;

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
        // Key Vault se accede directamente desde RealtimeGatewayAdapter
    })
    .ConfigureServices((context, services) =>
    {
        var configuration = context.Configuration;
        var realtimeGatewaySecretName = configuration["KeyVault:RealtimeGatewaySecretName"]
            ?? throw new InvalidOperationException("KeyVault:RealtimeGatewaySecretName no configurado.");

        // Application Insights
        services.AddApplicationInsightsTelemetryWorkerService();

        // HttpClient para Realtime Gateway
        services.AddHttpClient<RealtimeGatewayAdapter>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        // Puerto y adaptador - usa Key Vault directamente
        services.AddSingleton<IRealtimeGatewayPort>(sp =>
        {
            var httpClient = sp.GetRequiredService<IHttpClientFactory>().CreateClient();
            var logger = sp.GetRequiredService<ILogger<RealtimeGatewayAdapter>>();
            return new RealtimeGatewayAdapter(httpClient, configuration, realtimeGatewaySecretName, logger);
        });

        // Caso de uso
        services.AddScoped<NotificarExportJobUseCase>(sp =>
        {
            var realtimeGateway = sp.GetRequiredService<IRealtimeGatewayPort>();
            var logger = sp.GetRequiredService<ILogger<NotificarExportJobUseCase>>();
            return new NotificarExportJobUseCase(realtimeGateway, logger);
        });

        // Function
        services.AddScoped<FnNotifyExportJob>();
    })
    .Build();

host.Run();