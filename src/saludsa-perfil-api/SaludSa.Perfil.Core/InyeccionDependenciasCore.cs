using Microsoft.Extensions.DependencyInjection;
using SaludSa.Perfil.Core.Aplicacion.CasosDeUso;
using SaludSa.Perfil.Core.Aplicacion.Puertos;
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
        services.AddScoped<IObtenerMenuUsuarioCasoDeUso, ObtenerMenuUsuarioCasoDeUso>();
        services.AddScoped<IListarPerfilesCasoDeUso, ListarPerfilesCasoDeUso>();
        services.AddScoped<IBuscarPerfilesCasoDeUso, BuscarPerfilesCasoDeUso>();
        services.AddScoped<IObtenerPerfilPorIdCasoDeUso, ObtenerPerfilPorIdCasoDeUso>();
        services.AddScoped<ICrearPerfilCasoDeUso, CrearPerfilCasoDeUso>();
        services.AddScoped<IActualizarPerfilCasoDeUso, ActualizarPerfilCasoDeUso>();
        services.AddScoped<ICambiarEstadoPerfilCasoDeUso, CambiarEstadoPerfilCasoDeUso>();

        // Agrupar casos de uso para reducir parámetros del constructor del controlador
        services.AddScoped<CasosDeUsoPerfilOpciones>(sp => new CasosDeUsoPerfilOpciones
        {
            ObtenerMenuUsuario = sp.GetRequiredService<IObtenerMenuUsuarioCasoDeUso>(),
            ListarPerfiles = sp.GetRequiredService<IListarPerfilesCasoDeUso>(),
            BuscarPerfiles = sp.GetRequiredService<IBuscarPerfilesCasoDeUso>(),
            ObtenerPerfilPorId = sp.GetRequiredService<IObtenerPerfilPorIdCasoDeUso>(),
            CrearPerfil = sp.GetRequiredService<ICrearPerfilCasoDeUso>(),
            ActualizarPerfil = sp.GetRequiredService<IActualizarPerfilCasoDeUso>(),
            CambiarEstadoPerfil = sp.GetRequiredService<ICambiarEstadoPerfilCasoDeUso>()
        });

        return services;
    }
}

