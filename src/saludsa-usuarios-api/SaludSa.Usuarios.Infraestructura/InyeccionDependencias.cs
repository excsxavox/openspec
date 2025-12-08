using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Infraestructura.Repositorios;
using SaludSa.Usuarios.Infraestructura.Persistencia;

namespace SaludSa.Usuarios.Infraestructura;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa de Infraestructura
    /// </summary>
    public static IServiceCollection AgregarInfraestructuraUsuarios(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // DbContext
        var cadenaConexion = configuration.GetConnectionString("UsuariosDatabase")
            ?? throw new InvalidOperationException("La cadena de conexión 'UsuariosDatabase' no está configurada");

        services.AddDbContext<UsuarioContextoDb>(options =>
        {
            options.UseSqlServer(cadenaConexion, sqlOptions =>
            {
                sqlOptions.CommandTimeout(30);
                sqlOptions.EnableRetryOnFailure(maxRetryCount: 3);
                sqlOptions.MigrationsAssembly(typeof(UsuarioContextoDb).Assembly.FullName);
            });
        });

        // Repositorios
        services.AddScoped<IUsuarioRepositorio, UsuarioRepositorio>();
        services.AddScoped<IEmpresaRepositorio, EmpresaRepositorio>();

        return services;
    }
}
