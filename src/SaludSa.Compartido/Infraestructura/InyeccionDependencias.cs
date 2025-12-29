using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using DinkToPdf;
using DinkToPdf.Contracts;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Infraestructura.Conexiones.Servicios;
using SaludSa.Compartido.Infraestructura.Servicios;
using SaludSa.Compartido.Logging.EventGrid;
using SaludSa.Compartido.Logging.KeyVault;

namespace SaludSa.Compartido.Infraestructura;

/// <summary>
/// Métodos de extensión para registrar servicios compartidos de infraestructura
/// </summary>
public static class InyeccionDependencias
{
    /// <summary>
    /// Registra los servicios de conexión a Microsoft Fabric
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="configuration">Configuración de la aplicación</param>
    /// <param name="sectionName">Nombre de la sección en appsettings (default: "Fabric")</param>
    /// <returns>Colección de servicios para encadenamiento</returns>
    public static IServiceCollection AgregarFabricConnection(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = "Fabric")
    {
        // Validar que la sección existe
        var fabricSection = configuration.GetSection(sectionName);
        if (!fabricSection.Exists())
        {
            throw new InvalidOperationException(
                $"La sección de configuración '{sectionName}' no se encontró en appsettings.json. " +
                "Asegúrate de que la sección 'Fabric' esté configurada correctamente.");
        }

        // Registrar opciones de configuración usando IOptions pattern
        services.Configure<FabricConnectionOptions>(fabricSection);

        // Registrar opciones como singleton para acceso directo (validando que se lea correctamente)
        services.AddSingleton(serviceProvider =>
        {
            var options = new FabricConnectionOptions();
            
            // Binding explícito con validación
            fabricSection.Bind(options);
            
            // Validar que los valores críticos se leyeron correctamente
            if (string.IsNullOrWhiteSpace(options.Server))
            {
                var serverValue = fabricSection["Server"];
                throw new InvalidOperationException(
                    $"La configuración '{sectionName}:Server' no se encontró o está vacía. " +
                    $"Valor leído: '{serverValue}'. " +
                    "Verifica que appsettings.json tenga la configuración correcta.");
            }
            
            if (string.IsNullOrWhiteSpace(options.Database))
            {
                var databaseValue = fabricSection["Database"];
                throw new InvalidOperationException(
                    $"La configuración '{sectionName}:Database' no se encontró o está vacía. " +
                    $"Valor leído: '{databaseValue}'. " +
                    "Verifica que appsettings.json tenga la configuración correcta.");
            }

            // Logging para diagnóstico (solo en desarrollo)
            var logger = serviceProvider.GetService<ILogger<FabricConnectionOptions>>();
            logger?.LogInformation(
                "Configuración de Fabric cargada - Server: {Server}, Database: {Database}, UseManagedIdentity: {UseManagedIdentity}",
                options.Server, options.Database, options.UseManagedIdentity);

            return options;
        });

        // Registrar factory de SqlClient
        services.AddScoped<IFabricSqlConnectionFactory>(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<FabricConnectionOptions>();
            var logger = serviceProvider.GetService<Microsoft.Extensions.Logging.ILogger<FabricSqlConnectionFactory>>();
            return new FabricSqlConnectionFactory(options, logger);
        });

        return services;
    }

    /// <summary>
    /// Registra el factory de DbContext para Entity Framework Core
    /// </summary>
    /// <typeparam name="TContext">Tipo del DbContext</typeparam>
    /// <param name="services">Colección de servicios</param>
    /// <param name="contextFactory">Factory para crear el DbContext</param>
    /// <returns>Colección de servicios para encadenamiento</returns>
    public static IServiceCollection AgregarFabricDbContext<TContext>(
        this IServiceCollection services,
        Func<DbContextOptions<TContext>, TContext> contextFactory)
        where TContext : DbContext
    {
        services.AddScoped<IFabricDbContextFactory<TContext>>(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<FabricConnectionOptions>();
            var logger = serviceProvider.GetService<ILogger<FabricDbContextFactory<TContext>>>();
            return new FabricDbContextFactory<TContext>(options, contextFactory, logger);
        });

        return services;
    }

    public static IServiceCollection AgregarInfraestructuraCompartida(
       this IServiceCollection services,
       IConfiguration configuration)
    {
        // Servicios de Hash
        services.AddSingleton<IServicioHash, ServicioHash>();

        // Servicios de Encriptación - obtener desde Key Vault
        services.AddSingleton<IServicioEncriptacion>(sp =>
        {
            var keyVault = sp.GetRequiredService<IServicioKeyVault>();
            var secretName = configuration["KeyVault:ClaveEncriptacion"] ?? "Affinity--Encriptacion--Key";
            
            string claveEncriptacion;
            try
            {
                claveEncriptacion = keyVault.ObtenerSecretoAsync(secretName).GetAwaiter().GetResult();
            }
            catch
            {
                // Fallback a configuración local
                claveEncriptacion = configuration["Seguridad:ClaveEncriptacion"]
                    ?? throw new InvalidOperationException("La clave de encriptación no está configurada");
            }
            
            return new ServicioEncriptacion(claveEncriptacion);
        });

        // Servicio PDF (DinkToPdf)
        services.AddSingleton<IConverter>(sp =>
        {
            // Para Linux/Mac usar: new SynchronizedConverter(new PdfTools())
            // Para Windows usar: new SynchronizedConverter(new PdfTools())
            return new SynchronizedConverter(new PdfTools());
        });

        // Registrar opciones de PDF desde configuración (opcional, si no existe usa valores por defecto)
        services.Configure<OpcionesPdf>(configuration.GetSection("Pdf"));

        // Registrar servicio PDF
        services.AddScoped<IServicioPdf, ServicioPdf>();

        return services;
    }
}

