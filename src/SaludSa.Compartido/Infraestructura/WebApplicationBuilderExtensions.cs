using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaludSa.Compartido.Logging.KeyVault;

namespace SaludSa.Compartido.Infraestructura;

/// <summary>
/// Extensiones para WebApplicationBuilder que centralizan configuraciones comunes
/// </summary>
public static class WebApplicationBuilderExtensions
{
    /// <summary>
    /// Configura el archivo shared-settings.json y Key Vault
    /// </summary>
    public static void ConfigurarConfiguracionCompartida(this WebApplicationBuilder builder)
    {
        builder.Configuration.AddJsonFile(
            Path.Combine(builder.Environment.ContentRootPath, "..", "..", "SaludSa.Compartido", "shared-settings.json"),
            optional: true,
            reloadOnChange: true);
        builder.Configuration.AddKeyVaultIfConfigured();
    }

    /// <summary>
    /// Registra el servicio de Key Vault (IServicioKeyVault)
    /// </summary>
    public static IServiceCollection ConfigurarKeyVault(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMemoryCache();
        services.Configure<OpcionesKeyVault>(configuration.GetSection("KeyVault"));
        services.AddSingleton<IServicioKeyVault, ServicioKeyVault>();
        return services;
    }

    /// <summary>
    /// Configura el logging con Event Grid
    /// </summary>
    public static IServiceCollection ConfigurarLoggingEventGrid(
        this IServiceCollection services,
        IConfiguration configuration,
        string servicioOrigenPorDefecto)
    {
        var servicioOrigen = configuration["Auditoria:ServicioOrigen"] ?? servicioOrigenPorDefecto;
        services.AgregarLoggingEventGrid(configuration, servicioOrigen);
        return services;
    }

    /// <summary>
    /// Configura CORS con la política "PermitirTodo" permitiendo cualquier origen, método y header
    /// </summary>
    public static IServiceCollection ConfigurarCorsPermitirTodo(
        this IServiceCollection services,
        params string[] exposedHeaders)
    {
        services.AddCors(options =>
        {
            options.AddPolicy("PermitirTodo", policy =>
            {
                var corsPolicy = policy.AllowAnyOrigin()
                      .AllowAnyMethod()
                      .AllowAnyHeader();

                if (exposedHeaders != null && exposedHeaders.Length > 0)
                {
                    corsPolicy.WithExposedHeaders(exposedHeaders);
                }
            });
        });
        return services;
    }

    /// <summary>
    /// Configura CORS con la política especificada desde la configuración
    /// </summary>
    public static IServiceCollection ConfigurarCorsDesdeConfiguracion(
        this IServiceCollection services,
        IConfiguration configuration,
        string nombrePolitica = "AllowAngular",
        string nombreSeccionConfig = "Cors:OrigenesPermitidos")
    {
        services.AddCors(options =>
        {
            options.AddPolicy(nombrePolitica, policy =>
            {
                var origenes = configuration.GetSection(nombreSeccionConfig).Get<string[]>();

                if (origenes == null || origenes.Length == 0)
                {
                    throw new InvalidOperationException(
                        $"La configuración '{nombreSeccionConfig}' no está definida o está vacía. " +
                        "Debe especificar al menos un origen permitido para CORS.");
                }

                policy.WithOrigins(origenes)
                      .AllowAnyMethod()
                      .AllowAnyHeader()
                      .AllowCredentials();
            });
        });
        return services;
    }

    /// <summary>
    /// Configura Health Checks básicos
    /// </summary>
    public static IServiceCollection ConfigurarHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddCheck("self", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy());
        return services;
    }
}
