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
        services.AddScoped<ServicioMapeoPerfilComponente>();

        // Casos de uso
        services.AddScoped<ObtenerMenuUsuarioCasoDeUso>();
        services.AddScoped<ListarPerfilesCasoDeUso>();
        services.AddScoped<BuscarPerfilesCasoDeUso>();
        services.AddScoped<ObtenerPerfilPorIdCasoDeUso>();
        services.AddScoped<CrearPerfilCasoDeUso>();
        services.AddScoped<ActualizarPerfilCasoDeUso>();
        services.AddScoped<CambiarEstadoPerfilCasoDeUso>();

        return services;
    }
}

