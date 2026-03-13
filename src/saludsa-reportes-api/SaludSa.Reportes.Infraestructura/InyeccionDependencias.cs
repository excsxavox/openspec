using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reportes.Aplicacion.Configuracion;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Exportacion.Excel;
using Reportes.Infraestructura.Mapping;
using Reportes.Infraestructura.Repositorios;
using Reportes.Infraestructura.Servicios;
using SaludSa.Compartido.Infraestructura;
namespace Reportes.Infraestructura;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra los servicios de la capa de infraestructura de Reportes.
    /// </summary>
    /// <param name="services">Colección de servicios.</param>
    /// <param name="configuration">Configuración de la aplicación.</param>
    /// <returns>Colección de servicios para encadenar.</returns>
    public static IServiceCollection AgregarInfraestructura(this IServiceCollection services, IConfiguration configuration)
    {
        // Registrar AutoMapper con los perfiles de este proyecto
        services.AddAutoMapper(typeof(ReporteVentasMappingProfile), typeof(ReporteCancelacionesMappingProfile));
        services.AddAutoMapper(typeof(ReporteVentasMappingProfile), typeof(ReporteVentasDesempenoMappingProfile));
        services.AddAutoMapper(typeof(ReporteMovimientoAgenciasMappingProfile));
        services.AddAutoMapper(typeof(ReporteSiniestrosMappingProfile));
        services.AddAutoMapper(typeof(ReporteDigitalizacionMappingProfile));
        services.AddAutoMapper(typeof(ReporteRequerimientosMappingProfile));

        // Registrar DbContext factory para Entity Framework
        services.AgregarFabricDbContext<ReportesDbContext>(options => new ReportesDbContext(options));
        
        // Registrar repositorios
        services.AddScoped<IVentaRepositorio, VentaRepositorio>();
        services.AddScoped<ITotalRepositorio, TotalRepositorio>();
        services.AddScoped<ICancelacionRepositorio, CancelacionRepositorio>();
        services.AddScoped<ICuotasCobradasRepositorio, CuotasCobradasRepositorio>();
        services.AddScoped<IDetallePagosRepositorio, DetallePagosRepositorio>();
        services.AddScoped<IAlertasRepositorio, AlertasRepositorio>();
        services.AddScoped<IMovimientoAgenciasRepositorio, MovimientoAgenciasRepositorio>();
        services.AddScoped<ISiniestrosRepositorio, SiniestrosRepositorio>();
        services.AddScoped<IDigitalizacionRepositorio, DigitalizacionRepositorio>();
        services.AddScoped<IRequerimientosRepositorio, RequerimientosRepositorio>();
        services.AddScoped<ILiquidacionResumenRepositorio, LiquidacionResumenRepositorio>();
        services.AddScoped<ILiquidacionMensualProductoRepositorio, LiquidacionMensualProductoRepositorio>();
        services.AddScoped<ILiquidacionDistribucionPrimasRepositorio, LiquidacionDistribucionPrimasRepositorio>();

        // Registrar servicios de infraestructura
        services.AddScoped<IBlobStorageService, BlobStorageService>();
        services.AddScoped<INombreSponsorServicio, NombreSponsorServicio>();
        services.AddScoped<IObtenerDatosSponsorParaReporteServicio, ObtenerDatosSponsorParaReporteServicio>();
        services.AddScoped<IResolverNombresFiltrosServicio, ResolverNombresFiltrosServicio>();
        services.AddScoped<IResolverNombresGruposProductoServicio, ResolverNombresGruposProductoServicio>();
        services.AddScoped<IResolverNombresProductosServicio, ResolverNombresProductosServicio>();
        services.AddScoped<IResolverNombresPlanesServicio, ResolverNombresPlanesServicio>();

        services.AddScoped<IVentasDesempenoRepositorio, VentasDesempenoRepositorio>();

        // Power BI Embedding - credenciales sensibles desde Key Vault con fallback a configuración local
        ConfigurarPowerBiOpciones(services, configuration);
        services.AddScoped<IPowerBiEmbedServicio, PowerBiEmbedServicio>();

        // Registrar implementación de auditoría HTTP
        services.AddScoped<IObtenerContextoHttpParaAuditoria, ObtenerContextoHttpParaAuditoriaServicio>();

        // DbContext para descargas (SQL Server transaccional; opcional si no hay conexión)
        ConfigurarReportesDescargasDbContext(services, configuration);
        
        // Registrar implementaciones de exportación
        services.AddScoped<IExportStrategy, ExportExcelStrategy>();
        services.AddScoped<IReporteBuilder, ExcelReporteBuilder>();  // Era "ExceslReporteBuilder"

        // Registrar orquestador de exportación (se resuelve después de ConfigurarLoggingEventGrid)
        services.AddScoped<IRegistradorAuditoriaExportacion>(sp =>
        {
            var auditoria = sp.GetRequiredService<IAuditoriaPort>();
            var logger = sp.GetRequiredService<ILoggerPort>();
            var config = sp.GetRequiredService<IConfiguration>();
            var servicioOrigen = config["Auditoria:ServicioOrigen"] ?? "SaludSa.Reportes.Api";
            var obtenerContextoHttp = sp.GetRequiredService<IObtenerContextoHttpParaAuditoria>();
            var httpContextAccessor = sp.GetService<IHttpContextAccessor>();
            var obtenerNombrePerfil = sp.GetService<IObtenerNombrePerfilPorUsuario>();
            var asignadorSecuencial = sp.GetService<IAsignadorSecuencialDescargaServicio>();
            var opciones = new OpcionesRegistradorAuditoria(config, httpContextAccessor, obtenerNombrePerfil, asignadorSecuencial);
            return new RegistradorAuditoriaExportacionServicio(auditoria, logger, servicioOrigen, obtenerContextoHttp, opciones);
        });
        services.AddScoped<IOrquestadorExportacionReporteServicio, OrquestadorExportacionReporteServicio>();
        services.AddScoped<IExportarReporteLiquidacionCompletoServicio, ExportarReporteLiquidacionCompletoServicio>();

        return services;
    }

    private static void ConfigurarPowerBiOpciones(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(sp =>
        {
            var seccion = configuration.GetSection(PowerBiOpciones.SeccionNombre);
            var opciones = new PowerBiOpciones();
            seccion.Bind(opciones);

            var keyVault = sp.GetService<IServicioKeyVault>();

            opciones.TenantId     = LeerSecretoConFallback(keyVault, configuration["KeyVault:PowerBiTenantId"]     ?? "PowerBi--TenantId",     seccion["TenantId"]);
            opciones.ClientId     = LeerSecretoConFallback(keyVault, configuration["KeyVault:PowerBiClientId"]     ?? "PowerBi--ClientId",     seccion["ClientId"]);
            opciones.ClientSecret = LeerSecretoConFallback(keyVault, configuration["KeyVault:PowerBiClientSecret"] ?? "PowerBi--ClientSecret", seccion["ClientSecret"]);
            opciones.WorkspaceId  = LeerSecretoConFallback(keyVault, configuration["KeyVault:PowerBiWorkspaceId"]  ?? "PowerBi--WorkspaceId",  seccion["WorkspaceId"]);

            return opciones;
        });
    }

    private static string LeerSecretoConFallback(IServicioKeyVault? keyVault, string nombreSecreto, string? valorFallback)
    {
        if (keyVault != null)
        {
            try
            {
                var valor = keyVault.ObtenerSecretoAsync(nombreSecreto).GetAwaiter().GetResult();
                if (!string.IsNullOrWhiteSpace(valor))
                    return valor;
            }
            catch
            {
                // Si Key Vault no está disponible, usa el valor de configuración local
            }
        }

        return valorFallback ?? string.Empty;
    }

    private static void ConfigurarReportesDescargasDbContext(IServiceCollection services, IConfiguration configuration)
    {
        var cadenaConexion = configuration.GetConnectionString("ReportesDescargasDatabase");
        var nombreSecreto = configuration["KeyVault:ReportesDescargasConnectionSecret"]
            ?? configuration["KeyVault:UsuariosConnectionSecret"];
        var usaKeyVault = string.IsNullOrEmpty(cadenaConexion) && !string.IsNullOrEmpty(nombreSecreto);

        if (!string.IsNullOrEmpty(cadenaConexion))
        {
            services.AddDbContext<ReportesDescargasDbContext>(options =>
            {
                options.UseSqlServer(cadenaConexion!, sqlOptions =>
                {
                    sqlOptions.CommandTimeout(30);
                    sqlOptions.EnableRetryOnFailure(maxRetryCount: 3);
                    sqlOptions.MigrationsAssembly(typeof(ReportesDescargasDbContext).Assembly.FullName);
                });
            });
            services.AddScoped<IDescargaReporteRepositorio, DescargaReporteRepositorio>();
            services.AddScoped<IAsignadorSecuencialDescargaServicio, AsignadorSecuencialDescargaServicio>();
            services.AddScoped<IGuardarRegistroDescargaServicio, GuardarRegistroDescargaServicio>();
        }
        else if (usaKeyVault)
        {
            services.AddDbContext<ReportesDescargasDbContext>((sp, options) =>
            {
                var keyVault = sp.GetRequiredService<IServicioKeyVault>();
                var conexion = keyVault.ObtenerSecretoAsync(nombreSecreto!).GetAwaiter().GetResult();
                if (!string.IsNullOrEmpty(conexion))
                {
                    options.UseSqlServer(conexion, sqlOptions =>
                    {
                        sqlOptions.CommandTimeout(30);
                        sqlOptions.EnableRetryOnFailure(maxRetryCount: 3);
                        sqlOptions.MigrationsAssembly(typeof(ReportesDescargasDbContext).Assembly.FullName);
                    });
                }
            });
            services.AddScoped<IDescargaReporteRepositorio, DescargaReporteRepositorio>();
            services.AddScoped<IAsignadorSecuencialDescargaServicio, AsignadorSecuencialDescargaServicio>();
            services.AddScoped<IGuardarRegistroDescargaServicio, GuardarRegistroDescargaServicio>();
        }
    }
}
