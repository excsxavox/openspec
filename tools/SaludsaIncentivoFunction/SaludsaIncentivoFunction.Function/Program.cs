using Azure.Extensions.AspNetCore.Configuration.Secrets;
using Azure.Identity;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.EventGrid;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.IncentivoFunction.Application.Puertos;
using SaludSa.IncentivoFunction.Application.UseCases;
using SaludSa.IncentivoFunction.Domain.Puertos;
using SaludSa.IncentivoFunction.Infrastructure.Adaptadores;
using HotChocolate.Execution;
using SaludSa.IncentivoFunction.Function;
using SaludSa.IncentivoFunction.Function.GraphQL;

var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureAppConfiguration((context, config) =>
    {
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

                if (estaEnAzure)
                {
                    credential = new ManagedIdentityCredential();
                }
                else
                {
                    var tenantId    = tempConfig["KeyVault:TenantId"];
                    var clientId    = tempConfig["KeyVault:ClientId"];
                    var clientSecret = tempConfig["KeyVault:ClientSecret"];

                    if (!string.IsNullOrWhiteSpace(tenantId) &&
                        !string.IsNullOrWhiteSpace(clientId) &&
                        !string.IsNullOrWhiteSpace(clientSecret))
                    {
                        credential = new ClientSecretCredential(tenantId, clientId, clientSecret);
                    }
                    else
                    {
                        credential = new DefaultAzureCredential(new DefaultAzureCredentialOptions
                        {
                            ExcludeInteractiveBrowserCredential = true
                        });
                    }
                }

                config.AddAzureKeyVault(new Uri(vaultUri), credential);
            }
            catch
            {
                // Key Vault opcional al arrancar; permite desarrollo local sin Key Vault
            }
        }
    })
    .ConfigureServices((context, services) =>
    {
        var configuration = context.Configuration;

        var ventasConnectionSecret = configuration["KeyVault:VentasConnectionSecret"]
            ?? throw new InvalidOperationException("KeyVault:VentasConnectionSecret no configurado.");

        // ============================================
        // APPLICATION INSIGHTS
        // ============================================
        services.AddApplicationInsightsTelemetryWorkerService();

        // ============================================
        // REGISTRAR SERVICIO DE KEY VAULT
        // ============================================
        services.AddMemoryCache();
        services.Configure<OpcionesKeyVault>(opciones =>
        {
            opciones.UrlKeyVault   = configuration["KeyVault:VaultUri"] ?? string.Empty;
            opciones.TenantId      = configuration["KeyVault:TenantId"];
            opciones.ClientId      = configuration["KeyVault:ClientId"];
            opciones.ClientSecret  = configuration["KeyVault:ClientSecret"];
            opciones.UsarManagedIdentity  = true;
            opciones.TiempoCacheSegundos  = 300;
        });
        services.AddSingleton<ILoggerPort, NoOpLoggerPort>();
        services.AddSingleton<IServicioKeyVault, ServicioKeyVault>();

        // ============================================
        // ADAPTADOR DE BASE DE DATOS (bdd-ventas-nexsa-dev)
        // Obtiene la cadena de conexión desde Key Vault usando el secreto "AZURE-SQ--VENTAS"
        // ============================================
        services.AddSingleton<IIncentivoPort>(sp =>
        {
            var keyVault   = sp.GetRequiredService<IServicioKeyVault>();
            var loggerPort = sp.GetRequiredService<ILoggerPort>();
            return new IncentivoAdaptador(keyVault, ventasConnectionSecret, loggerPort);
        });

        // ============================================
        // ADAPTADOR VENTAS (EF Core + LINQ)
        // ============================================
        services.AddSingleton<IVentasConsultaPort>(sp =>
        {
            var keyVault    = sp.GetRequiredService<IServicioKeyVault>();
            var loggerPort  = sp.GetRequiredService<ILoggerPort>();
            return new VentasConsultaAdaptador(keyVault, ventasConnectionSecret, loggerPort);
        });
        services.AddSingleton<IVentasResumenConsultaPort>(sp => sp.GetRequiredService<IVentasConsultaPort>());
        services.AddSingleton<IVentasHunterConsultaPort>(sp => sp.GetRequiredService<IVentasConsultaPort>());
        services.AddSingleton<IVentasInternacionalConsultaPort>(sp => sp.GetRequiredService<IVentasConsultaPort>());
        services.AddSingleton<IVentasEquipoZonificacionConsultaPort>(sp => sp.GetRequiredService<IVentasConsultaPort>());

        // ============================================
        // CASOS DE USO
        // ============================================
        services.AddScoped<IConsultarIncentivosUseCase, ConsultarIncentivosUseCase>();
        services.AddScoped<IConsultarVentasResumenUseCase, ConsultarVentasResumenUseCase>();
        services.AddScoped<IConsultarVentasResumenHunterUseCase, ConsultarVentasResumenHunterUseCase>();
        services.AddScoped<IConsultarDetalleIncentivosInternacionalUseCase, ConsultarDetalleIncentivosInternacionalUseCase>();
        services.AddScoped<IConsultarDetalleIncentivosInternacionalPorPlanUseCase, ConsultarDetalleIncentivosInternacionalPorPlanUseCase>();
        services.AddScoped<IConsultarDetalleIncentivosInternacionalPorPersonaUseCase, ConsultarDetalleIncentivosInternacionalPorPersonaUseCase>();
        services.AddScoped<IConsultarDetalleIncentivosInternacionalPorMesUseCase, ConsultarDetalleIncentivosInternacionalPorMesUseCase>();
        services.AddScoped<IConsultarDetalleHunterUseCase, ConsultarDetalleHunterUseCase>();

        // ============================================
        // GRAPHQL (HotChocolate)
        // ============================================
        services.AddGraphQLServer()
                .AddQueryType<VentasQuery>();

        // ============================================
        // FUNCIONES (adaptadores de entrada)
        // ============================================
        services.AddScoped<FnIncentivo>();
        services.AddScoped<FnGraphQL>();
    })
    .Build();

host.Run();
