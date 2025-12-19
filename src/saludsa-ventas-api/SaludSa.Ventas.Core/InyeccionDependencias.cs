using Microsoft.Extensions.DependencyInjection;

namespace SaludSa.Ventas.Nucleo;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa Core (Casos de Uso)
    /// </summary>
    public static IServiceCollection AgregarNucleoVentas(this IServiceCollection services)
    {
        // Aquí se registrarán los casos de uso cuando se implementen
        // Por ahora el microservicio solo consume catálogos del API de Catálogos

        return services;
    }
}

