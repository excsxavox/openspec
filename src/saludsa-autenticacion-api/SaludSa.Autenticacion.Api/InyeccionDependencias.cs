using Microsoft.Extensions.Configuration;
using SaludSa.Autenticacion.Nucleo;
using SaludSa.Autenticacion.Infraestructura;

namespace SaludSa.Autenticacion.Api;

public static class InyeccionDependencias
{
    public static IServiceCollection AgregarApiAutenticacion(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Configuración específica de la API
        // Por ejemplo: controladores, filtros, middlewares, etc.
        
        services.AgregarNucleoAutenticacion();
        services.AgregarInfraestructuraAutenticacion(configuration);
        
        return services;
    }
}

