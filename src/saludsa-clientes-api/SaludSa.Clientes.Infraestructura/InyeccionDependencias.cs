using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using SaludSa.Clientes.Infraestructura.DbContext;

namespace SaludSa.Clientes.Infraestructura;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa de Infraestructura
    /// </summary>
    public static IServiceCollection AgregarInfraestructuraClientes(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<ClientesDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("ClientesDb"),
                sqlOptions =>
                {
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 5,
                        maxRetryDelay: TimeSpan.FromSeconds(30),
                        errorNumbersToAdd: null);
                    sqlOptions.MigrationsAssembly(typeof(ClientesDbContext).Assembly.FullName);
                }));

        // Repositorios se agregarán aquí cuando se implementen

        return services;
    }
}
