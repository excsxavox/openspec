using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SaludSa.NotifyExportJobFunction.Application.UseCases;
using SaludSa.NotifyExportJobFunction.Domain.Ports;
using SaludSa.NotifyExportJobFunction.Infrastructure.Adapter;
using SaludSa.NotifyExportJobFunction.Function;
using SaludSa.Compartido.Logging.KeyVault;
using Azure.Identity;
using Azure.Extensions.AspNetCore.Configuration.Secrets;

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
        // CONFIGURACIÓN DE KEY VAULT
        // ============================================
        var tempConfig = config.Build();
        var vaultUri = tempConfig["KeyVault:VaultUri"];
        
        if (!string.IsNullOrEmpty(vaultUri))
        {
            try
            {
                Azure.Core.TokenCredential credential;

                // Detectar si estamos en Azure (App Service, VM, Function App, etc.)
                var estaEnAzure = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WEBSITE_INSTANCE_ID")) ||
                                !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("MSI_ENDPOINT")) ||
                                !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("IDENTITY_ENDPOINT"));

                // Si estamos en Azure, usar Managed Identity
                if (estaEnAzure)
                {
                    credential = new ManagedIdentityCredential();
                }
                else
                {
                    // En desarrollo local: usar credenciales de aplicación de Entra ID si están configuradas
                    var tenantId = tempConfig["KeyVault:TenantId"];
                    var clientId = tempConfig["KeyVault:ClientId"];
                    var clientSecret = tempConfig["KeyVault:ClientSecret"];

                    if (!string.IsNullOrWhiteSpace(tenantId) && 
                        !string.IsNullOrWhiteSpace(clientId) && 
                        !string.IsNullOrWhiteSpace(clientSecret))
                    {
                        credential = new ClientSecretCredential(tenantId, clientId, clientSecret);
                    }
                    else
                    {
                        // Fallback a DefaultAzureCredential solo si no hay credenciales configuradas
                        credential = new DefaultAzureCredential(new DefaultAzureCredentialOptions
                        {
                            ExcludeInteractiveBrowserCredential = true
                        });
                    }
                }

                config.AddAzureKeyVault(new Uri(vaultUri), credential);
                
                // Después de cargar Key Vault, mapear ServiceBus--ConnectionString a ServiceBusConnection
                // Los secrets de Key Vault con guiones dobles se convierten en dos puntos en la configuración
                // Necesitamos reconstruir la configuración para leer el valor de Key Vault
                var tempConfigAfterKeyVault = config.Build();
                var serviceBusFromKeyVault = tempConfigAfterKeyVault["ServiceBus:ConnectionString"];
                if (!string.IsNullOrWhiteSpace(serviceBusFromKeyVault))
                {
                    // Agregar el valor como configuración en memoria con alta prioridad
                    // Esto sobrescribirá cualquier valor previo de ServiceBusConnection
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        { "ServiceBusConnection", serviceBusFromKeyVault }
                    });
                }
            }
            catch
            {
                // Si falla la conexión a Key Vault, loguear y continuar
                // Esto permite que la aplicación funcione en desarrollo sin Key Vault
            }
        }
    })
    .ConfigureServices((context, services) =>
    {
        var configuration = context.Configuration;
        
            // Validar configuración requerida
        var realtimeGatewaySecretNameUsuarios = configuration["KeyVault:RealtimeGatewaySecretNameUsuarios"];
        var realtimeGatewaySecretNameReportes = configuration["KeyVault:RealtimeGatewaySecretNameReportes"] 
            ?? configuration["KeyVault:RealtimeGatewaySecretName"]; // Fallback al antiguo para compatibilidad

        if (string.IsNullOrWhiteSpace(realtimeGatewaySecretNameUsuarios))
        {
            throw new InvalidOperationException("KeyVault:RealtimeGatewaySecretNameUsuarios no configurado");
        }

        if (string.IsNullOrWhiteSpace(realtimeGatewaySecretNameReportes))
        {
            throw new InvalidOperationException("KeyVault:RealtimeGatewaySecretNameReportes no configurado (o KeyVault:RealtimeGatewaySecretName para compatibilidad)");
        }

        // ============================================
        // VALIDAR SERVICEBUSCONNECTION
        // ============================================
        // ServiceBusConnection se obtiene automáticamente desde Key Vault (secret "ServiceBus--ConnectionString")
        // o desde la configuración directa. Ya fue mapeado en ConfigureAppConfiguration.
        // Prioridad: Key Vault > Configuración directa
        var serviceBusConnectionFromKeyVault = configuration["ServiceBus:ConnectionString"];
        var serviceBusConnection = !string.IsNullOrWhiteSpace(serviceBusConnectionFromKeyVault)
            ? serviceBusConnectionFromKeyVault
            : configuration["ServiceBusConnection"];

        // Validar ServiceBusConnection
        if (string.IsNullOrWhiteSpace(serviceBusConnection) || 
            !serviceBusConnection.Contains("SharedAccessKey=") || 
            serviceBusConnection.EndsWith("SharedAccessKey="))
        {
            throw new InvalidOperationException("ServiceBusConnection no configurado");
        }
        
        // Si viene de Key Vault, asegurarse de que esté disponible como ServiceBusConnection para Azure Functions
        // Azure Functions busca específicamente "ServiceBusConnection" en la configuración
        if (!string.IsNullOrWhiteSpace(serviceBusConnectionFromKeyVault))
        {
            // Establecer como variable de entorno para que Azure Functions lo use
            Environment.SetEnvironmentVariable("ServiceBusConnection", serviceBusConnectionFromKeyVault);
        }

        // Application Insights
        services.AddApplicationInsightsTelemetryWorkerService();

        // ============================================
        // REGISTRAR SERVICIO DE KEY VAULT
        // ============================================
        services.AddMemoryCache();
        services.Configure<OpcionesKeyVault>(options =>
        {
            options.UrlKeyVault = configuration["KeyVault:VaultUri"] ?? string.Empty;
            options.TenantId = configuration["KeyVault:TenantId"];
            options.ClientId = configuration["KeyVault:ClientId"];
            options.ClientSecret = configuration["KeyVault:ClientSecret"];
            options.UsarManagedIdentity = true;
            options.TiempoCacheSegundos = 300;
        });

                services.AddSingleton<IServicioKeyVault, ServicioKeyVault>();

        // HttpClient para Realtime Gateway
        services.AddHttpClient<RealtimeGatewayAdapter>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        // Puerto y adaptador - usa IServicioKeyVault con fallback a configuración directa
        services.AddSingleton<IRealtimeGatewayPort>(sp =>
        {
            var httpClient = sp.GetRequiredService<IHttpClientFactory>().CreateClient();
            var keyVault = sp.GetRequiredService<IServicioKeyVault>();
            var logger = sp.GetRequiredService<ILogger<RealtimeGatewayAdapter>>();
            var directUrlUsuarios = configuration["RealtimeGateway:UrlUsuarios"];
            var directUrlReportes = configuration["RealtimeGateway:UrlReportes"] 
                ?? configuration["RealtimeGateway:Url"]; // Fallback al antiguo para compatibilidad
            return new RealtimeGatewayAdapter(
                httpClient, 
                keyVault, 
                realtimeGatewaySecretNameUsuarios,
                realtimeGatewaySecretNameReportes,
                logger, 
                configuration, 
                directUrlUsuarios,
                directUrlReportes);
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