using Microsoft.Extensions.DependencyInjection;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;

namespace SaludSa.Usuarios.Nucleo;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa Core (Casos de Uso y Servicios de Dominio)
    /// </summary>
    public static IServiceCollection AgregarNucleoUsuarios(this IServiceCollection services)
    {
        // Servicios de dominio
        services.AddScoped<IServicioJerarquiaCompania, ServicioJerarquiaCompania>();

        // Casos de uso
        services.AddScoped<CrearUsuarioCasoDeUso>();
        services.AddScoped<ObtenerUsuarioCasoDeUso>();
        services.AddScoped<ObtenerPorCorreoCasoDeUso>();
        services.AddScoped<ActualizarUsuarioCasoDeUso>();
        services.AddScoped<InactivarUsuarioCasoDeUso>();
        services.AddScoped<ListarUsuariosCasoDeUso>();
        services.AddScoped<ObtenerCompaniasJerarquicasCasoDeUso>();

        return services;
    }
}
