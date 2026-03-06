using Microsoft.Extensions.DependencyInjection;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Menu.Core.Aplicacion.Servicios;
using SaludSa.Menu.Core.Puertos.Entrada;

namespace SaludSa.Menu.Core.Aplicacion;

/// <summary>
/// Configuración de inyección de dependencias para la capa de Aplicación
/// </summary>
public static class InyeccionDependenciasAplicacion
{
    /// <summary>
    /// Registra los servicios de aplicación
    /// </summary>
    public static IServiceCollection AgregarAplicacionMenu(
        this IServiceCollection services)
    {
        services.AddScoped<IObtenerComponentesServicio, ObtenerComponentesServicio>();
        services.AddScoped<IObtenerMenuCompletoServicio, ObtenerMenuCompletoServicio>();
        services.AddScoped<IObtenerParametrizacionVentanaServicio, ObtenerParametrizacionVentanaServicio>();
        services.AddScoped<IPermisoServicio, PermisoServicio>();
        services.AddScoped<IComponenteUiPermisoServicio, ComponenteUiPermisoServicio>();
        services.AddScoped<IServicioValidacionPermisos, ServicioValidacionPermisos>();

        return services;
    }
}

