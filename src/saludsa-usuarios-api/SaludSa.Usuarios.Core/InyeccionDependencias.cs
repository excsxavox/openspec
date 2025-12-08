using Microsoft.Extensions.DependencyInjection;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

namespace SaludSa.Usuarios.Nucleo;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa Core (Casos de Uso)
    /// </summary>
    public static IServiceCollection AgregarNucleoUsuarios(this IServiceCollection services)
    {
        // Casos de uso
        services.AddScoped<CrearUsuarioCasoDeUso>();
        services.AddScoped<ObtenerUsuarioCasoDeUso>();
        services.AddScoped<ObtenerPorHashCorreoCasoDeUso>();
        services.AddScoped<ActualizarUsuarioCasoDeUso>();
        services.AddScoped<EliminarUsuarioCasoDeUso>();
        services.AddScoped<ListarUsuariosCasoDeUso>();

        return services;
    }
}
