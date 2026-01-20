using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaludSa.BlobStorage.Infraestructura.Repositorios;
using SaludSa.BlobStorage.Infraestructura.Servicios;
using SaludSa.BlobStorage.Nucleo.BlobStorage.Dominio.Repositorios;

namespace SaludSa.BlobStorage.Infraestructura;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa de Infraestructura
    /// </summary>
    public static IServiceCollection AgregarInfraestructuraBlobStorage(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Factory para gestionar múltiples conexiones de Blob Storage
        services.AddSingleton<IBlobStorageConnectionFactory, BlobStorageConnectionFactory>();

        // Repositorio
        services.AddScoped<IBlobStorageRepositorio, BlobStorageRepositorio>();

        return services;
    }
}
