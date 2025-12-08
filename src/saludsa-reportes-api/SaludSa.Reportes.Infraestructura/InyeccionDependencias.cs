using Microsoft.Extensions.DependencyInjection;

namespace Reportes.Infraestructura;

public static class InyeccionDependencias
{
    public static IServiceCollection AgregarInfraestructura(this IServiceCollection services)
    {
        // Configuración de la capa de infraestructura
        // Agregar repositorios, DbContext, servicios externos, etc.
        return services;
    }
}
