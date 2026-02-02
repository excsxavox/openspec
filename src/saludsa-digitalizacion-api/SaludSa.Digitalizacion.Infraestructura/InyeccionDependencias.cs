using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaludSa.Digitalizacion.Infraestructura.Repositorios;
using SaludSa.Digitalizacion.Infraestructura.Servicios;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Dominio.Repositorios;

namespace SaludSa.Digitalizacion.Infraestructura;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa de Infraestructura
    /// </summary>
    public static IServiceCollection AgregarInfraestructuraDigitalizacion(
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
