using Microsoft.Extensions.DependencyInjection;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.CasosDeUso;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Servicios;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline.Handlers;

namespace SaludSa.Autenticacion.Core;

/// <summary>
/// Configuración de inyección de dependencias para la capa Core
/// </summary>
public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa Core (Casos de Uso y Handlers)
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <returns>Colección de servicios para encadenamiento</returns>
    public static IServiceCollection AgregarNucleoAutenticacion(this IServiceCollection services)
    {
        // ==================== CASOS DE USO ====================
        services.AddScoped<ValidarCorreoCasoDeUso>();
        services.AddScoped<DevolucionLlamadaCasoDeUso>();
        services.AddScoped<RefrescarTokenCasoDeUso>();
        services.AddScoped<CerrarSesionCasoDeUso>();

        // ==================== HANDLERS DEL PIPELINE (CHAIN OF RESPONSIBILITY) ====================
        services.AddScoped<ValidarStateHandler>();
        services.AddScoped<IntercambiarTokenMicrosoftHandler>();
        services.AddScoped<ValidarCorreoHashHandler>();
        services.AddScoped<ObtenerUsuarioHandler>();
        services.AddScoped<GenerarTokenHandler>();
        services.AddScoped<AlmacenarSesionHandler>();
        services.AddScoped<RegistrarAuditoriaHandler>();
        services.AddScoped<IFabricaCadenaCallback, FabricaCadenaCallback>();
        services.AddScoped<IServiciosRefrescoToken, ServiciosRefrescoToken>();

        return services;
    }
}
