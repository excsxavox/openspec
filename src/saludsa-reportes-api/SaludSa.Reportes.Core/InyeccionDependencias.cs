using Microsoft.Extensions.DependencyInjection;

namespace Reportes.Aplicacion;

public static class InyeccionDependencias
{
    public static IServiceCollection AgregarAplicacion(this IServiceCollection services)
    {
        // Configuración de la capa de aplicación
        // Agregar servicios, mediadores, validadores, etc.
        return services;
    }
}
