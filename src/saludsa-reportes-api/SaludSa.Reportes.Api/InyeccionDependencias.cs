using Microsoft.Extensions.DependencyInjection;

namespace Reportes.Api;

public static class InyeccionDependencias
{
    public static IServiceCollection AgregarApi(this IServiceCollection services)
    {
        // Configuración específica de la API
        return services;
    }
}
