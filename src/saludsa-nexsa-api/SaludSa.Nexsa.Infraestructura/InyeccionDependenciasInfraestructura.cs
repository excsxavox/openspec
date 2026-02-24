using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaludSa.Nexsa.Core.Puertos;
using SaludSa.Nexsa.Infraestructura.Persistencia;
using SaludSa.Nexsa.Infraestructura.Repositorios;

namespace SaludSa.Nexsa.Infraestructura;

/// <summary>
/// Configuración de inyección de dependencias para la capa Infraestructura de Nexsa.
/// </summary>
public static class InyeccionDependenciasInfraestructura
{
    /// <summary>
    /// Agrega los servicios de infraestructura (DbContext, repositorios).
    /// </summary>
    /// <param name="services">Colección de servicios</param>
    /// <param name="configuration">Configuración de la aplicación</param>
    /// <returns>Colección de servicios para encadenamiento</returns>
    public static IServiceCollection AgregarInfraestructuraNexsa(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var cadenaConexion = configuration.GetConnectionString("Nexsa")
            ?? "Server=(localdb)\\mssqllocaldb;Database=Nexsa;Trusted_Connection=True;TrustServerCertificate=True;";

        services.AddDbContext<NexsaContextoDb>(options =>
        {
            options.UseSqlServer(cadenaConexion, sqlOptions =>
            {
                sqlOptions.CommandTimeout(30);
                sqlOptions.EnableRetryOnFailure(maxRetryCount: 3);
                sqlOptions.MigrationsAssembly(typeof(NexsaContextoDb).Assembly.FullName);
            });
        });

        services.AddScoped<IProductoRepositorio, ProductoRepositorio>();
        services.AddScoped<ITransaccionRepositorio, TransaccionRepositorio>();

        return services;
    }
}
