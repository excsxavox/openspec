using Microsoft.Extensions.DependencyInjection;
using SaludSa.Perfil.Core.Aplicacion.CasosDeUso;
using SaludSa.Perfil.Core.Aplicacion.Servicios;

namespace SaludSa.Perfil.Core;

/// <summary>
/// Configuración de inyección de dependencias para la capa Core
/// </summary>
public static class InyeccionDependenciasCore
{
    public static IServiceCollection AgregarNucleoPerfil(this IServiceCollection services)
    {
        // Servicios de dominio
        services.AddScoped<ServicioConstruccionMenu>();

        // Casos de uso
        services.AddScoped<ObtenerMenuUsuarioCasoDeUso>();

        return services;
    }
}

