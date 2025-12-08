using Microsoft.Extensions.DependencyInjection;
using Reportes.Aplicacion.CasosUso;

namespace Reportes.Aplicacion;

public static class InyeccionDependencias
{
    public static IServiceCollection AgregarAplicacion(this IServiceCollection services)
    {
        // Registrar casos de uso
        services.AddScoped<ObtenerFiltrosVentasCasoDeUso>();
        services.AddScoped<ConsultarVentasCasoDeUso>();
        
        return services;
    }
}
