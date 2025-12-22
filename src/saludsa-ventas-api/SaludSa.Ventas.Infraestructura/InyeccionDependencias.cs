using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaludSa.Ventas.Core.Certificado.Dominio.Puertos;
using SaludSa.Ventas.Infraestructura.Adaptadores;
using SaludSa.Ventas.Infraestructura.Clientes;

namespace SaludSa.Ventas.Infraestructura;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa de Infraestructura
    /// </summary>
    public static IServiceCollection AgregarInfraestructuraVentas(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Cliente HTTP para consumir API de Catálogos Maestros/Detalles
        // Solo se usa para obtener el catálogo "CERTIFICADOS" con las variables
        var catalogosApiUrl = configuration["CatalogosApi:BaseUrl"] ?? "http://localhost:7006";
        
        services.AddHttpClient<ICatalogosApiClient, CatalogosApiClient>(client =>
        {
            client.BaseAddress = new Uri(catalogosApiUrl);
            client.Timeout = TimeSpan.FromSeconds(30);
            client.DefaultRequestHeaders.Add("Accept", "application/json");
        });

        // Cliente HTTP para consumir DIRECTAMENTE la API de Affinity
        // Usa las credenciales de Key Vault: Affinity:Username, Affinity:Password, Affinity:BaseUrl
        var affinityBaseUrl = configuration["Affinity:BaseUrl"];
        
        // Log para debugging - verificar qué URL se está usando
        Console.WriteLine($"============================================");
        Console.WriteLine($"🔍 CONFIGURACIÓN AFFINITY:");
        Console.WriteLine($"   BaseUrl: {affinityBaseUrl ?? "❌ NULL"}");
        Console.WriteLine($"   Username: {configuration["Affinity:Username"] ?? "❌ NULL"}");
        Console.WriteLine($"============================================");
        
        if (string.IsNullOrEmpty(affinityBaseUrl))
        {
            throw new InvalidOperationException(
                "Affinity:BaseUrl no está configurado. " +
                "Debe agregarse al Key Vault como 'Affinity--BaseUrl'");
        }
        
        services.AddHttpClient<IAffinityApiClient, AffinityApiClient>(client =>
        {
            // IMPORTANTE: BaseAddress DEBE terminar con '/' para que las rutas relativas funcionen correctamente
            var baseUri = affinityBaseUrl.EndsWith("/") ? affinityBaseUrl : affinityBaseUrl + "/";
            client.BaseAddress = new Uri(baseUri);
            client.Timeout = TimeSpan.FromSeconds(60);
            client.DefaultRequestHeaders.Add("Accept", "application/json");
        });

        // Registrar adaptadores (Puertos -> Implementaciones)
        services.AddScoped<IAffinityApiPort, AffinityApiAdapter>();
        services.AddScoped<ICatalogosPort, CatalogosAdapter>();

        return services;
    }
}

