using Microsoft.Extensions.Configuration;
using SaludSa.Usuarios.Nucleo;
using SaludSa.Usuarios.Infraestructura;

namespace SaludSa.Usuarios.Api;

public static class InyeccionDependencias
{
    public static IServiceCollection AgregarApiUsuarios(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        // Configuración específica de la API
        // Por ejemplo: controladores, filtros, middlewares, etc.
        
        services.AgregarNucleoUsuarios();
        services.AgregarInfraestructuraUsuarios(configuration);
        
        return services;
    }
}

