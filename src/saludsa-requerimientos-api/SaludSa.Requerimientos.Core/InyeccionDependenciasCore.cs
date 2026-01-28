using Microsoft.Extensions.DependencyInjection;
using SaludSa.Requerimientos.Core.Aplicacion.CasosDeUso;

namespace SaludSa.Requerimientos.Core;

/// <summary>
/// Configuración de inyección de dependencias para la capa Core
/// </summary>
public static class InyeccionDependenciasCore
{
    public static IServiceCollection AgregarNucleoRequerimientos(this IServiceCollection services)
    {
        services.AddScoped<CrearSolicitudCasoDeUso>();
        services.AddScoped<ConsultarRequerimientosCasoDeUso>();

        return services;
    }
}
