using Microsoft.Extensions.DependencyInjection;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

namespace SaludSa.Ventas.Nucleo;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa Core (Casos de Uso)
    /// </summary>
    public static IServiceCollection AgregarNucleoVentas(this IServiceCollection services)
    {
        // Casos de uso de Certificado
        services.AddScoped<GenerarCertificadoCasoDeUso>();

        return services;
    }
}

