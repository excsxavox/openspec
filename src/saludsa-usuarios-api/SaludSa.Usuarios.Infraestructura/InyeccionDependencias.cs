using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Infraestructura.Repositorios;
using SaludSa.Usuarios.Infraestructura.Persistencia;
using SaludSa.Usuarios.Infraestructura.Servicios;
using SaludSa.Usuarios.Infraestructura.Workers;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Validaciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.EventGrid;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Perfil.Api.Grpc;
using Grpc.Net.Client;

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
        // DbContext con interceptor de auditoría y cadena obtenida desde Key Vault
        var servicioOrigen = configuration["Auditoria:ServicioOrigen"] ?? "SaludSa.Usuarios.Api";

        services.AddDbContext<UsuarioContextoDb>((sp, options) =>
        {
            var keyVault = sp.GetRequiredService<IServicioKeyVault>();
            var nombreSecreto = configuration["KeyVault:UsuariosConnectionSecret"] ?? "UsuariosDatabase";
            var cadenaConexion = keyVault.ObtenerSecretoAsync(nombreSecreto)
                .GetAwaiter()
                .GetResult();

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
        services.AddScoped<ICompaniaRepositorio, CompaniaRepositorio>();
        services.AddScoped<IJerarquiaRolRepositorio, JerarquiaRolRepositorio>();
        services.AddScoped<ICompaniaRolRepositorio, CompaniaRolRepositorio>();
        services.AddScoped<IJerarquiaZonaRepositorio, JerarquiaZonaRepositorio>();
        services.AddScoped<ILugarRepositorio, LugarRepositorio>();
        services.AddScoped<IUsuarioZonaRepositorio, UsuarioZonaRepositorio>();
        services.AddScoped<IUsuarioLugarRepositorio, UsuarioLugarRepositorio>();

        // Cliente gRPC para Perfil API
        var perfilGrpcUrl = configuration["gRPC:PerfilUrl"] 
            ?? "http://localhost:5002";

        services.AddGrpcClient<PerfilGrpc.PerfilGrpcClient>(options =>
        {
            options.Address = new Uri(perfilGrpcUrl);
        })
        .ConfigureChannel(channel =>
        {
            channel.HttpHandler = new System.Net.Http.SocketsHttpHandler
            {
                EnableMultipleHttp2Connections = true,
                KeepAlivePingDelay = TimeSpan.FromSeconds(60),
                KeepAlivePingTimeout = TimeSpan.FromSeconds(30)
            };
        });

        services.AddScoped<IClientePerfilGrpc, ClientePerfilGrpc>();

        // Cliente gRPC para Catálogos API
        services.AgregarClienteGrpcCatalogos(configuration);

        // Servicios de dominio
        services.AddScoped<SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios.IServicioPerfilUsuario, ServicioPerfilUsuario>();
        services.AddScoped<SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios.IServicioExternalEntraId, ServicioExternalEntraId>();
        services.AddScoped<SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios.IServicioInternalEntraId, ServicioInternalEntraId>();
        services.AddScoped<SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios.IServicioExcelPlantilla, ServicioExcelPlantilla>();
        services.AddScoped<SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios.IServicioJerarquiaZona, SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios.ServicioJerarquiaZona>();
        services.AddScoped<SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios.IServicioJerarquiaLugar, SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios.ServicioJerarquiaLugar>();

        // Puertos de aplicación
        services.AddScoped<SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos.IConstructorPlantillaUsuarioExcel, ConstructorPlantillaUsuarioExcel>();

        // Servicio de exportación a Excel
        services.AddScoped<ExcelExportService>();

        // ============================================
        // SERVICIOS DE CARGA MASIVA (BULK LOAD)
        // ============================================
        
        // Repositorio de BulkLoadJob
        services.AddSingleton<IBulkLoadJobRepositorio, BulkLoadJobRepositorio>();

        // Servicios de Blob Storage
        services.AddScoped<IBlobStorageService, BlobStorageService>();

        // Servicios de carga masiva
        services.AddScoped<BulkLoadServiceBusService>();
        services.AddScoped<ExcelBulkLoadService>();
        services.AddScoped<BulkLoadMapperService>();
                // Servicio para consultar API de Perfiles
        services.AddHttpClient<PerfilApiService>((sp, client) =>
        {
            var configuration = sp.GetRequiredService<IConfiguration>();
            var baseUrl = configuration["PerfilApi:BaseUrl"] 
                ?? "https://app-perfil-dev-caccdhdpdre2brfw.eastus2-01.azurewebsites.net";
            client.BaseAddress = new Uri(baseUrl);
            client.Timeout = TimeSpan.FromSeconds(30);
        });
        services.AddScoped<PerfilApiService>();

        // Chain of Responsibility para validaciones
        services.AddScoped<IValidacionHandler>(sp =>
        {
            var handler1 = new ValidacionCamposRequeridosHandler();
            var handler2 = new ValidacionDigitosCedulaHandler();
            var handler3 = new ValidacionEmailHandler();
            var handler4 = new ValidacionCatalogosHandler();

            handler1.SetNext(handler2).SetNext(handler3).SetNext(handler4);
            return handler1;
        });

        // Casos de uso
        services.AddScoped<BulkLoadJobService>();

        // SignalR Notification Service
        services.AddScoped<IRealtimeNotificationService, BulkLoadSignalRNotificationService>();

        // Worker para procesar jobs de carga masiva
        services.AddHostedService<BulkLoadWorker>();

        return services;
    }
}
