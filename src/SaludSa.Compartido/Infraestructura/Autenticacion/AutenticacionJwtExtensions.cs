using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaludSa.Autenticacion.Api.Grpc;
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
    /// Si el parámetro validarSesionesActivas es true, debe registrarse manualmente una implementación
    /// de IServicioValidacionSesion en el microservicio.
    /// Si es false (por defecto), registra ServicioValidacionSesionNoOp que no valida sesiones.
    /// Debe llamarse en Program.cs antes de builder.Build().
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="configuration">Configuración de la aplicación</param>
    /// <param name="validarSesionesActivas">
    /// Si es true, el microservicio debe proporcionar su propia implementación de IServicioValidacionSesion.
    /// Si es false (por defecto), se registra ServicioValidacionSesionNoOp que no valida sesiones.
    /// </param>
    /// <returns>Colección de servicios para encadenar llamadas</returns>
    public static IServiceCollection AgregarAutenticacionJwt(
        this IServiceCollection services,
        IConfiguration configuration,
        bool validarSesionesActivas = false)
    {
        // Registrar proveedor de configuración JWT compartido (obtiene valores desde Key Vault)
        services.AddSingleton<IProveedorConfiguracionJwt, ProveedorConfiguracionJwtCompartido>();

        // Registrar adaptador de infraestructura que implementa el puerto
        services.AddScoped<IServicioValidacionToken, ServicioValidacionTokenJwe>();

        // Si NO se validan sesiones activas, registrar implementación NoOp por defecto
        if (!validarSesionesActivas)
        {
            services.AddScoped<IServicioValidacionSesion, ServicioValidacionSesionNoOp>();
        }
        // Si validarSesionesActivas = true, el microservicio debe registrar su propia implementación

        return services;
    }

    /// <summary>
    /// Agrega validación de sesiones activas vía gRPC contra el microservicio de autenticación.
    /// Usar este método en microservicios que NO manejan sesiones directamente (perfil, menu, etc.).
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="configuration">Configuración de la aplicación</param>
    /// <param name="autenticacionGrpcUrlKey">
    /// Clave de configuración para la URL del servicio gRPC de autenticación.
    /// Por defecto: "gRPC:ServicioAutenticacionUrl"
    /// </param>
    /// <returns>Colección de servicios para encadenar llamadas</returns>
    public static IServiceCollection AgregarValidacionSesionGrpc(
        this IServiceCollection services,
        IConfiguration configuration,
        string autenticacionGrpcUrlKey = "gRPC:ServicioAutenticacionUrl")
    {
        if (string.IsNullOrWhiteSpace(autenticacionGrpcUrlKey))
        {
            throw new ArgumentNullException(nameof(autenticacionGrpcUrlKey), "La clave de configuración para la URL del servicio gRPC de autenticación es requerida");
        }
        var autenticacionGrpcUrl = configuration[autenticacionGrpcUrlKey]; // Puerto por defecto de autenticacion-api
        
        if (string.IsNullOrWhiteSpace(autenticacionGrpcUrl))
        {
            throw new InvalidOperationException($"La configuración '{autenticacionGrpcUrlKey}' no está definida o está vacía");
        }

        // Registrar cliente gRPC de autenticación
        services.AddGrpcClient<AutenticacionGrpc.AutenticacionGrpcClient>(options =>
        {
            options.Address = new Uri(autenticacionGrpcUrl);
        })
        .ConfigureChannel(channel =>
        {
            channel.HttpHandler = new SocketsHttpHandler
            {
                EnableMultipleHttp2Connections = true,
                KeepAlivePingDelay = TimeSpan.FromSeconds(60),
                KeepAlivePingTimeout = TimeSpan.FromSeconds(30)
            };
        });

        // Registrar implementación de validación de sesión vía gRPC
        services.AddScoped<IServicioValidacionSesion, ServicioValidacionSesionGrpc>();

        return services;
    }
}

