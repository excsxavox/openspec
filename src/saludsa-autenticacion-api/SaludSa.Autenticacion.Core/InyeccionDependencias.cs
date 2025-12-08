using Microsoft.Extensions.DependencyInjection;
using SaludSa.Autenticacion.Nucleo.Autenticacion.Aplicacion.CasosDeUso;
using SaludSa.Autenticacion.Nucleo.Autenticacion.Aplicacion.Pipeline.Handlers;

namespace SaludSa.Autenticacion.Nucleo;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa Core (Casos de Uso y Handlers)
    /// </summary>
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

        return services;
    }
}
