using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace SaludSa.Compartido.Infraestructura.Servicios;

/// <summary>
/// Extensiones para registrar el servicio de cifrado RSA en el contenedor de DI
/// </summary>
public static class ServicioCifradoRSAExtensions
{
    /// <summary>
    /// Registra el servicio de cifrado RSA en el contenedor de DI
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="configuration">Configuración de la aplicación</param>
    /// <param name="opcionesSection">Sección de configuración para opciones RSA (default: "CifradoRSA")</param>
    /// <returns>IServiceCollection para encadenamiento</returns>
    /// <example>
    /// <code>
    /// // En appsettings.json
    /// {
    ///   "CifradoRSA": {
    ///     "TamanoClave": 2048,
    ///     "TiempoCacheClavesSegundos": 3600
    ///   },
    ///   "KeyVault": {
    ///     "RSA": {
    ///       "PrivateKeySecret": "Ventas-RSA-PrivateKey",
    ///       "PublicKeySecret": "Ventas-RSA-PublicKey"
    ///     }
    ///   }
    /// }
    /// 
    /// // En Program.cs
    /// builder.Services.AgregarServicioCifradoRSA(builder.Configuration);
    /// </code>
    /// </example>
    public static IServiceCollection AgregarServicioCifradoRSA(
        this IServiceCollection services,
        IConfiguration configuration,
        string opcionesSection = "CifradoRSA")
    {
        if (services == null)
        {
            throw new ArgumentNullException(nameof(services));
        }

        if (configuration == null)
        {
            throw new ArgumentNullException(nameof(configuration));
        }

        // Registrar opciones de configuración
        services.Configure<OpcionesCifradoRSA>(configuration.GetSection(opcionesSection));

        // Registrar el servicio (Scoped para que pueda usar IMemoryCache)
        services.AddScoped<IServicioCifradoRSA, ServicioCifradoRSA>();

        return services;
    }
}
