using System.Net.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Digitalizacion.Core.Puertos.Salida;
using SaludSa.Digitalizacion.Infraestructura.Persistencia;
using SaludSa.Digitalizacion.Infraestructura.Repositorios;
using SaludSa.Digitalizacion.Infraestructura.Servicios;
using SaludSa.Perfil.Api.Grpc;
using SaludSa.Usuarios.Api.Grpc;

namespace SaludSa.Digitalizacion.Infraestructura;

/// <summary>
/// Configuración de inyección de dependencias para la capa de Infraestructura
/// </summary>
public static class InyeccionDependenciasInfraestructura
{
    /// <summary>
    /// Registra los servicios de infraestructura
    /// </summary>
    public static IServiceCollection AgregarInfraestructuraDigitalizacion(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // DbContext usando Key Vault
        services.AddDbContext<DigitalizacionContextoDb>((sp, options) =>
        {
            var keyVault = sp.GetRequiredService<IServicioKeyVault>();
            var secretName = configuration["KeyVault:DigitalizacionConnectionSecret"]
                ?? "DigitalizacionDatabase";
            var cadenaConexion = keyVault.ObtenerSecretoAsync(secretName)
                .GetAwaiter().GetResult();

            options.UseSqlServer(cadenaConexion, sqlOptions =>
            {
                sqlOptions.CommandTimeout(30);
                sqlOptions.EnableRetryOnFailure(maxRetryCount: 3);
                sqlOptions.MigrationsAssembly(typeof(DigitalizacionContextoDb).Assembly.FullName);
            });
        });

        // Repositorios
        services.AddScoped<IRegistroDigitalizacionRepositorio, RegistroDigitalizacionRepositorio>();
        services.AddScoped<IDocumentoDigitalizacionRepositorio, DocumentoDigitalizacionRepositorio>();
        services.AddScoped<ILogAuditoriaRepositorio, LogAuditoriaRepositorio>();

        // Clientes gRPC
        var usuariosGrpcUrl = configuration["gRPC:ServicioUsuariosUrl"]
            ?? throw new InvalidOperationException("La configuración 'gRPC:ServicioUsuariosUrl' es requerida");

        var perfilGrpcUrl = configuration["gRPC:ServicioPerfilUrl"]
            ?? throw new InvalidOperationException("La configuración 'gRPC:ServicioPerfilUrl' es requerida");

        services.AddGrpcClient<UsuariosGrpc.UsuariosGrpcClient>(options =>
        {
            options.Address = new Uri(usuariosGrpcUrl);
        });

        services.AddGrpcClient<PerfilGrpc.PerfilGrpcClient>(options =>
        {
            options.Address = new Uri(perfilGrpcUrl);
        });

        // Servicios de infraestructura
        services.AddScoped<IServicioAlmacenamientoArchivos, ServicioAlmacenamientoArchivosLocal>();
        services.AddScoped<IServicioUsuarioExterno, ClienteGrpcUsuario>();

        return services;
    }
}
