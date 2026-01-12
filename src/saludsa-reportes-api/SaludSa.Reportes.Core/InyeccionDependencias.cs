using Microsoft.Extensions.DependencyInjection;
using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.CasosDeUso.Providers;
using Reportes.Aplicacion.Puertos;

namespace Reportes.Aplicacion;

public static class InyeccionDependencias
{
    public static IServiceCollection AgregarAplicacion(this IServiceCollection services)
    {
        // Registrar casos de uso
        services.AddScoped<ObtenerFiltrosVentasCasoDeUso>();
        services.AddScoped<ConsultarVentasCasoDeUso>();
        services.AddScoped<ConsultarTotalesCasoDeUso>();
        services.AddScoped<ObtenerFiltrosCancelacionesCasoDeUso>();
        services.AddScoped<ConsultarCancelacionesCasoDeUso>();
        services.AddScoped<ObtenerFiltrosVentasDesempenoCasoDeUso>();
        services.AddScoped<ConsultarVentasDesempenoCasoDeUso>();
        services.AddScoped<ObtenerFiltrosCuotasCobradasCasoDeUso>();
        services.AddScoped<ConsultarCuotasCobradasCasoDeUso>();
        
        // Registrar servicios de exportación
        services.AddScoped<ExportService>();
        services.AddScoped<ExportStrategyFactory>();
        services.AddScoped<ExportJobService>();
        
        // Registrar providers de datos
        services.AddScoped<IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteVentasExportarRequest, Reportes.Aplicacion.DTOs.ReporteVentasItemDto>, ReporteVentasDataProvider>();
        services.AddScoped<IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteTotalExportarRequest, Reportes.Aplicacion.DTOs.ReporteTotalItemDto>, ReporteTotalDataProvider>();
        services.AddScoped<IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteCancelacionesExportarRequest, Reportes.Aplicacion.DTOs.ReporteCancelacionesItemDto>, ReporteCancelacionesDataProvider>();
        services.AddScoped<IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteVentasDesempenoExportarRequest, Reportes.Aplicacion.DTOs.ReporteVentasDesempenoItemDto>, VentasDesempenoDataProvider>();
        services.AddScoped<IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteCuotasCobradasExportarRequest, Reportes.Aplicacion.DTOs.ReporteCuotasCobradasItemDto>, CuotasCobradasDataProvider>();
        
        return services;
    }
}