using Microsoft.Extensions.DependencyInjection;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Repositorios;

namespace Reportes.Infraestructura;

public static class InyeccionDependencias
{
    public static IServiceCollection AgregarInfraestructura(this IServiceCollection services)
    {
        // Registrar repositorios
        services.AddScoped<IVentaRepositorio, VentaRepositorio>();
        
        return services;
    }
}
