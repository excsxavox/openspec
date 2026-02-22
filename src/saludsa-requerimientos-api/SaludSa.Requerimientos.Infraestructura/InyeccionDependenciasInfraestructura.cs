using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Requerimientos.Core.Puertos;
using SaludSa.Requerimientos.Infraestructura.Persistencia;
using SaludSa.Requerimientos.Infraestructura.Repositorios;
using SaludSa.Requerimientos.Infraestructura.Servicios;

namespace SaludSa.Requerimientos.Infraestructura;

/// <summary>
/// Configuración de inyección de dependencias para la capa de Infraestructura
/// </summary>
public static class InyeccionDependenciasInfraestructura
{
    /// <summary>
    /// Agrega los servicios de infraestructura (DbContext, repositorios) al contenedor de dependencias
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="configuration">Configuración de la aplicación</param>
    /// <returns>Colección de servicios para encadenamiento</returns>
    public static IServiceCollection AgregarInfraestructuraRequerimientos(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // DbContext usando Key Vault
        services.AddDbContext<RequerimientosContextoDb>((sp, options) =>
        {
            var keyVault = sp.GetRequiredService<IServicioKeyVault>();
            var secretName = configuration["KeyVault:RequerimientosConnectionSecret"]
                ?? "RequerimientosDatabase";
            var cadenaConexion = keyVault.ObtenerSecretoAsync(secretName)
                .GetAwaiter().GetResult();

            options.UseSqlServer(cadenaConexion, sqlOptions =>
            {
                sqlOptions.CommandTimeout(30);
                sqlOptions.EnableRetryOnFailure(maxRetryCount: 3);
                sqlOptions.MigrationsAssembly(typeof(RequerimientosContextoDb).Assembly.FullName);
            });
        });

        services.AddScoped<IRepositorioSolicitud, RepositorioSolicitud>();

        // Clientes gRPC
        services.AgregarClienteGrpcUsuarios(configuration);
        services.AgregarClienteGrpcConexionExterna(configuration);

        // Servicios
        services.AddScoped<IObtencionDatosEmpresaServicio, ObtencionDatosEmpresaServicio>();

        return services;
    }
}
