using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Infraestructura.Repositorios;
using SaludSa.Usuarios.Infraestructura.Persistencia;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.EventGrid;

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
        // DbContext con interceptor de auditoría
        var cadenaConexion = configuration.GetConnectionString("UsuariosDatabase")
            ?? throw new InvalidOperationException("La cadena de conexión 'UsuariosDatabase' no está configurada");

        var servicioOrigen = configuration["Auditoria:ServicioOrigen"] ?? "SaludSa.Usuarios.Api";

        services.AddDbContext<UsuarioContextoDb>((sp, options) =>
        {
            options.UseSqlServer(cadenaConexion, sqlOptions =>
            {
                sqlOptions.CommandTimeout(30);
                sqlOptions.EnableRetryOnFailure(maxRetryCount: 3);
                sqlOptions.MigrationsAssembly(typeof(UsuarioContextoDb).Assembly.FullName);
            });

            // Agregar interceptor de auditoría automática para cambios críticos
            var auditoria = sp.GetService<IAuditoriaPort>();
            var httpContextAccessor = sp.GetService<IHttpContextAccessor>();
            
            if (auditoria != null)
            {
                options.AddInterceptors(
                    new AuditoriaInterceptor(auditoria, httpContextAccessor, servicioOrigen));
            }
        });

        // Repositorios
        services.AddScoped<IUsuarioRepositorio, UsuarioRepositorio>();
        services.AddScoped<IEmpresaRepositorio, EmpresaRepositorio>();

        return services;
    }
}
