using Microsoft.Extensions.Configuration;
using SaludSa.Autenticacion.Core;
using SaludSa.Autenticacion.Infraestructura;

namespace SaludSa.Autenticacion.Api;

/// <summary>
/// Configuración de inyección de dependencias para la capa API
/// </summary>
public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa API y sus dependencias (Core e Infraestructura)
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="configuration">Configuración de la aplicación</param>
    /// <returns>Colección de servicios para encadenamiento</returns>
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

