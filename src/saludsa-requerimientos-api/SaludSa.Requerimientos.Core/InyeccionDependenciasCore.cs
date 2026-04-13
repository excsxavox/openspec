using Microsoft.Extensions.DependencyInjection;
using SaludSa.Requerimientos.Core.Aplicacion.CasosDeUso;

namespace SaludSa.Requerimientos.Core;

/// <summary>
/// Configuración de inyección de dependencias para la capa Core
/// </summary>
public static class InyeccionDependenciasCore
{
    /// <summary>
    /// Agrega los casos de uso de la capa Core al contenedor de dependencias
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <returns>Colección de servicios para encadenamiento</returns>
    public static IServiceCollection AgregarNucleoRequerimientos(this IServiceCollection services)
    {
        services.AddScoped<GenerarRequerimientoCasoDeUso>();
        services.AddScoped<CrearSolicitudCasoDeUso>();
        services.AddScoped<ConsultarRequerimientosCasoDeUso>();
        services.AddScoped<ObtenerProductosRequerimientoCasoDeUso>();

        return services;
    }
}
