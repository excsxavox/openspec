using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reportes.Aplicacion.Puertos;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Logging.Abstractions;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Exportacion.Excel;
using Reportes.Infraestructura.Mapping;
using Reportes.Infraestructura.Repositorios;
using Reportes.Infraestructura.Servicios;
using SaludSa.Compartido.Infraestructura;
using Reportes.Infraestructura.Workers;

namespace Reportes.Infraestructura;

public static class InyeccionDependencias
{
    public static IServiceCollection AgregarInfraestructura(this IServiceCollection services)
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
        services.AddSingleton<IExportJobRepositorio, ExportJobRepositorio>();
        services.AddScoped<ICancelacionRepositorio, CancelacionRepositorio>();
        services.AddScoped<ICuotasCobradasRepositorio, CuotasCobradasRepositorio>();
        services.AddScoped<IAlertasRepositorio, AlertasRepositorio>();
        services.AddScoped<IMovimientoAgenciasRepositorio, MovimientoAgenciasRepositorio>();
        services.AddScoped<ISiniestrosRepositorio, SiniestrosRepositorio>();
        services.AddScoped<IDigitalizacionRepositorio, DigitalizacionRepositorio>();
        services.AddScoped<IRequerimientosRepositorio, RequerimientosRepositorio>();
        
        // Registrar servicios de infraestructura
        services.AddScoped<IBlobStorageService, BlobStorageService>();
        services.AddScoped<INombreSponsorServicio, NombreSponsorServicio>();
        services.AddScoped<IObtenerDatosSponsorParaReporteServicio, ObtenerDatosSponsorParaReporteServicio>();
        services.AddSingleton<ServiceBusService>();
        services.AddHostedService<ServiceBusWorker>();
        services.AddScoped<IRealtimeNotificationService, SignalRNotificationService>();

        services.AddScoped<IVentasDesempenoRepositorio, VentasDesempenoRepositorio>();
        
        // Registrar implementaciones de exportación
        services.AddScoped<IExportStrategy, ExportExcelStrategy>();
        services.AddScoped<IReporteBuilder, ExcelReporteBuilder>();  // Era "ExceslReporteBuilder"

        // Registrar orquestador de exportación (se resuelve después de ConfigurarLoggingEventGrid)
        services.AddScoped<IObtenerContextoHttpParaAuditoria, ObtenerContextoHttpParaAuditoriaServicio>();
        services.AddScoped<IRegistradorAuditoriaExportacion>(sp =>
        {
            var auditoria = sp.GetRequiredService<IAuditoriaPort>();
            var logger = sp.GetRequiredService<ILoggerPort>();
            var config = sp.GetRequiredService<IConfiguration>();
            var servicioOrigen = config["Auditoria:ServicioOrigen"] ?? "SaludSa.Reportes.Api";
            var obtenerContextoHttp = sp.GetRequiredService<IObtenerContextoHttpParaAuditoria>();
            var httpContextAccessor = sp.GetService<IHttpContextAccessor>();
            var obtenerNombrePerfil = sp.GetService<IObtenerNombrePerfilPorUsuario>();
            return new RegistradorAuditoriaExportacionServicio(auditoria, logger, servicioOrigen, obtenerContextoHttp, httpContextAccessor, obtenerNombrePerfil);
        });
        services.AddScoped<IOrquestadorExportacionReporteServicio, OrquestadorExportacionReporteServicio>();

        return services;
    }
}
