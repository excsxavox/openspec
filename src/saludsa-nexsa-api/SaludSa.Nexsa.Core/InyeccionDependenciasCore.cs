using Microsoft.Extensions.DependencyInjection;
using SaludSa.Nexsa.Core.Aplicacion.CasosDeUso;

namespace SaludSa.Nexsa.Core;

/// <summary>
/// Configuración de inyección de dependencias para la capa Core de Nexsa.
/// </summary>
public static class InyeccionDependenciasCore
{
    /// <summary>
    /// Agrega los casos de uso de Productos y Transacciones al contenedor.
    /// </summary>
    public static IServiceCollection AgregarNucleoNexsa(this IServiceCollection services)
    {
        services.AddScoped<ListarProductosCasoDeUso>();
        services.AddScoped<CrearProductoCasoDeUso>();
        services.AddScoped<ActualizarProductoCasoDeUso>();
        services.AddScoped<EliminarProductoCasoDeUso>();
        services.AddScoped<ObtenerProductoPorIdCasoDeUso>();

        services.AddScoped<ListarTransaccionesCasoDeUso>();
        services.AddScoped<CrearTransaccionCasoDeUso>();
        services.AddScoped<ActualizarTransaccionCasoDeUso>();
        services.AddScoped<EliminarTransaccionCasoDeUso>();
        services.AddScoped<ObtenerTransaccionPorIdCasoDeUso>();

        return services;
    }
}
