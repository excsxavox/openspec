using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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
        var catalogosApiUrl = configuration["CatalogosApi:BaseUrl"] ?? "http://localhost:7006";
        
        services.AddHttpClient<ICatalogosApiClient, CatalogosApiClient>(client =>
        {
            client.BaseAddress = new Uri(catalogosApiUrl);
            client.Timeout = TimeSpan.FromSeconds(30);
            client.DefaultRequestHeaders.Add("Accept", "application/json");
        });

        return services;
    }
}

