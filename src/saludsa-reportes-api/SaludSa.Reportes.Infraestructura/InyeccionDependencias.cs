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

        // Registrar DbContext factory para Entity Framework (con interceptor cross-database para LAKEHOUSE_NEXSA)
        services.AddScoped<ReportesFabricDbContextFactory>();
        services.AddScoped<SaludSa.Compartido.Infraestructura.Conexiones.Fabric.IFabricDbContextFactory<ReportesDbContext>>(
            sp => sp.GetRequiredService<ReportesFabricDbContextFactory>());
        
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
        services.AddScoped<ILiquidacionTotalesCabeceraRepositorio, LiquidacionTotalesCabeceraRepositorio>();
        services.AddScoped<ILiquidacionPagosMensualesPrimerPagoDesgloseRepositorio, LiquidacionPagosMensualesPrimerPagoDesgloseRepositorio>();
        services.AddScoped<ILiquidacionPagosMensualesSegundoPagoDesgloseRepositorio, LiquidacionPagosMensualesSegundoPagoDesgloseRepositorio>();
        services.AddScoped<ILiquidacionCobrosNoRealizadosDesgloceRepositorio, LiquidacionCobrosNoRealizadosDesgloceRepositorio>();
        services.AddScoped<ILiquidacionCabeceraSubDetalleDiarioRepositorio, LiquidacionCabeceraSubDetalleDiarioRepositorio>();
        services.AddScoped<ITarifaPlanProductoComponentesPrimasRepositorio, TarifaPlanProductoComponentesPrimasRepositorio>();
        services.AddScoped<ILiquidacionTotalesPrimaRepositorio, LiquidacionTotalesPrimaRepositorio>();

        // Registrar servicios de infraestructura
        services.AddScoped<IBlobStorageService, BlobStorageService>();
        services.AddScoped<INombreSponsorServicio, NombreSponsorServicio>();
        services.AddScoped<IObtenerDatosSponsorParaReporteServicio, ObtenerDatosSponsorParaReporteServicio>();
        services.AddScoped<IResolverNombresFiltrosServicio, ResolverNombresFiltrosServicio>();
        services.AddScoped<IResolverNombresGruposProductoServicio, ResolverNombresGruposProductoServicio>();
        services.AddScoped<IResolverNombresProductosServicio, ResolverNombresProductosServicio>();
        services.AddScoped<IResolverNombresPlanesServicio, ResolverNombresPlanesServicio>();

        services.AddScoped<IVentasDesempenoRepositorio, VentasDesempenoRepositorio>();

        // Power BI Embedding - credenciales sensibles resueltas por el servicio desde Key Vault
        services.AddSingleton(configuration.GetSection(PowerBiOpciones.SeccionNombre).Get<PowerBiOpciones>()
            ?? new PowerBiOpciones());
        services.AddScoped<IPowerBiEmbedServicio, PowerBiEmbedServicio>();

        // Registrar implementación de auditoría HTTP
        services.AddScoped<IObtenerContextoHttpParaAuditoria, ObtenerContextoHttpParaAuditoriaServicio>();

        // DbContext para descargas (SQL Server transaccional; opcional si no hay conexión)
        ConfigurarReportesDescargasDbContext(services, configuration);
        
        // Registrar implementaciones de exportación (misma instancia para IReporteBuilder y ExcelReporteBuilder)
        services.AddScoped<IExportStrategy, ExportExcelStrategy>();
        services.AddScoped<ExcelReporteBuilder>();
        services.AddScoped<IReporteBuilder>(sp => sp.GetRequiredService<ExcelReporteBuilder>());
        services.AddScoped<ExportarIncentivosPorAgenciaFlujoEjecutivoDesdeVentasServicio>();
        services.AddScoped<ExportarIncentivoMisVentasDesdeVentasServicio>();
        services.AddScoped<ExportarIncentivosPorPuntosConsultaYTotalDesdeVentasServicio>();
        services.AddScoped<ExportarIncentivosPorVentasConsultaYTotalDesdeVentasServicio>();

        services.AddScoped<IExportarFacturacionDetalleLiquidacionServicio, ExportarFacturacionDetalleLiquidacionServicio>();
        services.AddScoped<IExportarResumenIncentivosPuntosServicio, ExportarResumenIncentivosPuntosServicio>();
        services.AddScoped<IExportarResumenIncentivosVentasMensualServicio, ExportarResumenIncentivosVentasMensualServicio>();
        services.AddScoped<IExportarDetalleIncentivosPuntosServicio, ExportarDetalleIncentivosPuntosServicio>();
        services.AddScoped<IResolverTextoPerfilFiltrosCabeceraIncentivosServicio>(sp =>
            new ResolverTextoPerfilFiltrosCabeceraIncentivosServicio(
                sp.GetService<IObtenerNombresPerfilesPorIds>(),
                sp.GetService<IObtenerNombrePerfilPorId>()));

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
