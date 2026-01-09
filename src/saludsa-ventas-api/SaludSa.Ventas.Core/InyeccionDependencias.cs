using Microsoft.Extensions.DependencyInjection;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Personas.CasosDeUso;

namespace SaludSa.Ventas.Nucleo;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa Core (Casos de Uso con sus puertos de entrada)
    /// </summary>
    public static IServiceCollection AgregarNucleoVentas(this IServiceCollection services)
    {
        // Casos de uso de Personas
        services.AddScoped<ConsultarPersonasCasoDeUso>();
        services.AddScoped<ObtenerPersonaCasoDeUso>();
        services.AddScoped<CrearPersonaCasoDeUso>();
        services.AddScoped<ActualizarPersonaCasoDeUso>();
        services.AddScoped<EliminarPersonaCasoDeUso>();

        // Casos de uso de Ventas
        services.AddScoped<ConsultarVentasCasoDeUso>();
        services.AddScoped<ObtenerVentaCasoDeUso>();
        services.AddScoped<CrearVentaCasoDeUso>();
        services.AddScoped<ActualizarVentaCasoDeUso>();
        services.AddScoped<EliminarVentaCasoDeUso>();

        return services;
    }
}
