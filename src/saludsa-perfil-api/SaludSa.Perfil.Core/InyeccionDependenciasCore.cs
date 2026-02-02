using Microsoft.Extensions.DependencyInjection;
using SaludSa.Perfil.Core.Aplicacion.CasosDeUso;
using SaludSa.Perfil.Core.Aplicacion.Servicios;

namespace SaludSa.Perfil.Core;

/// <summary>
/// Configuración de inyección de dependencias para la capa Core
/// </summary>
public static class InyeccionDependenciasCore
{
    /// <summary>
    /// Agrega los servicios y casos de uso de la capa Core al contenedor de dependencias
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <returns>Colección de servicios para encadenamiento</returns>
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

        // Agrupar casos de uso para reducir parámetros del constructor del controlador
        services.AddScoped<CasosDeUsoPerfilOpciones>(sp => new CasosDeUsoPerfilOpciones
        {
            ObtenerMenuUsuario = sp.GetRequiredService<ObtenerMenuUsuarioCasoDeUso>(),
            ListarPerfiles = sp.GetRequiredService<ListarPerfilesCasoDeUso>(),
            BuscarPerfiles = sp.GetRequiredService<BuscarPerfilesCasoDeUso>(),
            ObtenerPerfilPorId = sp.GetRequiredService<ObtenerPerfilPorIdCasoDeUso>(),
            CrearPerfil = sp.GetRequiredService<CrearPerfilCasoDeUso>(),
            ActualizarPerfil = sp.GetRequiredService<ActualizarPerfilCasoDeUso>(),
            CambiarEstadoPerfil = sp.GetRequiredService<CambiarEstadoPerfilCasoDeUso>()
        });

        return services;
    }
}

