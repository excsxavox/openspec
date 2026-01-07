using Microsoft.Extensions.DependencyInjection;
using Reportes.Aplicacion.Puertos;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Exportacion.Excel;
using Reportes.Infraestructura.Mapping;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Infraestructura;

namespace Reportes.Infraestructura;

public static class InyeccionDependencias
{
    public static IServiceCollection AgregarInfraestructura(this IServiceCollection services)
    {
        // Registrar AutoMapper con los perfiles de este proyecto
        services.AddAutoMapper(typeof(ReporteVentasMappingProfile), typeof(ReporteVentasDesempenoMappingProfile));

        // Registrar DbContext factory para Entity Framework
        services.AgregarFabricDbContext<ReportesDbContext>(options => new ReportesDbContext(options));
        
        // Registrar repositorios
        services.AddScoped<IVentaRepositorio, VentaRepositorio>();
        services.AddScoped<ITotalRepositorio, TotalRepositorio>();
        services.AddScoped<IVentasDesempenoRepositorio, VentasDesempenoRepositorio>();
        
        // Registrar implementaciones de exportación
        services.AddScoped<IReporteBuilder, ExcelReporteBuilder>();
        services.AddScoped<IExportStrategy, ExportExcelStrategy>();
        
        return services;
    }
}
