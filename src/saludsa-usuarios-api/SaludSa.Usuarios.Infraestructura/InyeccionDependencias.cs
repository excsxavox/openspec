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
using SaludSa.Compartido.Infraestructura.Persistencia;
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
            // Intentar obtener cadena de conexión directamente desde ConnectionStrings (desarrollo)
            var cadenaConexion = configuration.GetConnectionString("UsuariosDatabase");
            
            // Si no está en ConnectionStrings, obtener desde Key Vault (producción)
            if (string.IsNullOrEmpty(cadenaConexion) || cadenaConexion == "CADENA_DE_CONEXION_AQUI")
            {
                var nombreSecreto = configuration["KeyVault:UsuariosConnectionSecret"];
                if (string.IsNullOrEmpty(nombreSecreto))
                {
                    throw new InvalidOperationException(
                        "No hay cadena de conexión a la base de Usuarios. " +
                        "En local (Development): defina ConnectionStrings:UsuariosDatabase en appsettings.Development.json " +
                        "o ejecute dotnet user-secrets set \"ConnectionStrings:UsuariosDatabase\" \"<cadena>\" " +
                        "desde el proyecto SaludSa.Usuarios.Api. " +
                        "En entornos con Key Vault: configure KeyVault:UsuariosConnectionSecret en configuración.");
                }

                // Obtener cadena de conexión desde Key Vault
                var keyVault = sp.GetRequiredService<IServicioKeyVault>();
                cadenaConexion = keyVault.ObtenerSecretoAsync(nombreSecreto)
                    .GetAwaiter()
                    .GetResult();

                if (string.IsNullOrEmpty(cadenaConexion))
                {
                    throw new InvalidOperationException(
                        $"No se encontró el secreto '{nombreSecreto}' en Key Vault o está vacío");
                }
            }

            options.UseSqlServer(cadenaConexion, sqlOptions =>
            {
                sqlOptions.CommandTimeout(30);
                sqlOptions.EnableRetryOnFailure(maxRetryCount: 3);
                sqlOptions.MigrationsAssembly(typeof(UsuarioContextoDb).Assembly.FullName);
            });

            // Rellenar UsuarioCreacion/UsuarioModificacion desde el token en entidades EntidadAuditable
            var httpContextAccessor = sp.GetService<IHttpContextAccessor>();
            options.AddInterceptors(new RellenarAuditoriaEntidadInterceptor(httpContextAccessor));

            // Interceptor de auditoría automática para cambios críticos (Event Grid)
            var auditoria = sp.GetService<IAuditoriaPort>();
            if (auditoria != null)
            {
                options.AddInterceptors(new AuditoriaInterceptor(auditoria, httpContextAccessor, servicioOrigen));
            }
        });

        // Repositorios
        services.AddScoped<IUsuarioRepositorio, UsuarioRepositorio>();
        services.AddScoped<ICompaniaRepositorio, CompaniaRepositorio>();
        services.AddScoped<ICompaniaNegocioRepositorio, CompaniaNegocioRepositorio>();
        services.AddScoped<IJerarquiaZonaRepositorio, JerarquiaZonaRepositorio>();
        services.AddScoped<ILugarRepositorio, LugarRepositorio>();
        services.AddScoped<IUsuarioZonaRepositorio, UsuarioZonaRepositorio>();
        services.AddScoped<IUsuarioLugarRepositorio, UsuarioLugarRepositorio>();

        // Cliente gRPC para Perfil API
        var perfilGrpcUrl = configuration["gRPC:PerfilUrl"] 
            ?? throw new InvalidOperationException("La configuración 'gRPC:PerfilUrl' es requerida y no está definida.");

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

        // Servicios de dominio (implementados en infraestructura)
        services.AddScoped<SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios.IServicioPerfilUsuario, ServicioPerfilUsuario>();
        services.AddScoped<SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios.IServicioExternalEntraId, ServicioExternalEntraId>();
        services.AddScoped<SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios.IServicioInternalEntraId, ServicioInternalEntraId>();
        services.AddScoped<SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios.IServicioExcelPlantilla, ServicioExcelPlantilla>();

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

        // Servicios de carga masiva (Service Bus opcional en local)
        var serviceBusConnectionString = configuration["ServiceBus:ConnectionString"];
        if (string.IsNullOrWhiteSpace(serviceBusConnectionString))
        {
            services.AddScoped<IBulkLoadServiceBusService, BulkLoadServiceBusServiceNoOp>();
        }
        else
        {
            services.AddScoped<BulkLoadServiceBusService>();
            services.AddScoped<IBulkLoadServiceBusService>(sp => sp.GetRequiredService<BulkLoadServiceBusService>());
        }

        services.AddScoped<ExcelBulkLoadService>();
        services.AddScoped<BulkLoadMapperService>();
        
        // Servicio para consultar API de Perfiles vía gRPC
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
        services.AddScoped<IBulkLoadJobService>(sp => sp.GetRequiredService<BulkLoadJobService>());

        // SignalR Notification Service
        services.AddScoped<IRealtimeNotificationService, BulkLoadSignalRNotificationService>();

        if (!string.IsNullOrWhiteSpace(serviceBusConnectionString))
        {
            // Worker para procesar jobs de carga masiva
            services.AddHostedService<BulkLoadWorker>();

            // Worker para recuperar jobs atascados en cola
            services.AddHostedService<Workers.BulkLoadJobRecoveryWorker>();
        }

        return services;
    }
}
