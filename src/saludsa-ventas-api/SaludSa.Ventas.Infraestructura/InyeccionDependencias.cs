using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios;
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
        // Cliente gRPC para consumir el microservicio de Catalogos (Redis/Affinity y BD)
        // Usa la configuración compartida: gRPC:CatalogosUrl (Key Vault: gRPC--CatalogosUrl)
        services.AgregarClienteGrpcCatalogos(configuration);

        // Cliente HTTP para consumir DIRECTAMENTE la API de Affinity
        // Usa las credenciales de Key Vault: Affinity:Username, Affinity:Password, Affinity:BaseUrl
        var affinityBaseUrl = configuration["Affinity:BaseUrl"];
        
        if (string.IsNullOrEmpty(affinityBaseUrl))
        {
            throw new InvalidOperationException(
                "Affinity:BaseUrl no está configurado. " +
                "Debe agregarse al Key Vault como 'Affinity--BaseUrl'");
        }
        
        services.AddHttpClient<IAffinityApiCliente, AffinityApiCliente>(client =>
        {
            // IMPORTANTE: BaseAddress DEBE terminar con '/' para que las rutas relativas funcionen correctamente
            var baseUri = affinityBaseUrl.EndsWith("/") ? affinityBaseUrl : affinityBaseUrl + "/";
            client.BaseAddress = new Uri(baseUri);
            client.Timeout = TimeSpan.FromSeconds(60);
            client.DefaultRequestHeaders.Add("Accept", "application/json");
        });

        // Registrar servicios (Servicios -> Implementaciones)
        services.AddScoped<IServicioAffinityApi, ServicioAffinityApi>();
        services.AddScoped<IServicioCatalogos, ServicioCatalogos>();

        return services;
    }
}
