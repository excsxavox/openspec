using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaludSa.Compartido.Aplicacion.Abstracciones;

namespace SaludSa.Compartido.Infraestructura.Autenticacion;

/// <summary>
/// Extensiones para configurar autenticación JWT (JWE) en los microservicios.
/// Registra el adaptador de infraestructura que implementa el puerto de validación de tokens.
/// </summary>
public static class AutenticacionJwtExtensions
{
    /// <summary>
    /// Agrega los servicios necesarios para validación de tokens JWT (JWE).
    /// Registra el adaptador ServicioValidacionTokenJwe que implementa IServicioValidacionToken.
    /// Debe llamarse en Program.cs antes de builder.Build().
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="configuration">Configuración de la aplicación</param>
    /// <returns>Colección de servicios para encadenar llamadas</returns>
    public static IServiceCollection AgregarAutenticacionJwt(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Registrar adaptador de infraestructura que implementa el puerto
        services.AddScoped<IServicioValidacionToken, ServicioValidacionTokenJwe>();

        return services;
    }
}

