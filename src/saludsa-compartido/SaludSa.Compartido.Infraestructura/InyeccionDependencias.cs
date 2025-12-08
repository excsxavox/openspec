using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using SaludSa.Compartido.Infraestructura.Servicios;

namespace SaludSa.Compartido.Infraestructura;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios compartidos de infraestructura
    /// </summary>
    public static IServiceCollection AgregarInfraestructuraCompartida(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        // Servicios de Hash
        services.AddSingleton<IServicioHash, ServicioHash>();

        // Servicios de Encriptación
        var claveEncriptacion = configuration["Seguridad:ClaveEncriptacion"] 
            ?? throw new InvalidOperationException("La clave de encriptación no está configurada");
        services.AddSingleton<IServicioEncriptacion>(sp => new ServicioEncriptacion(claveEncriptacion));

        return services;
    }
}


