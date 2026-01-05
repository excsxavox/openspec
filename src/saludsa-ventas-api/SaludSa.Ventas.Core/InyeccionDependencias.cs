using Microsoft.Extensions.DependencyInjection;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Puertos;

namespace SaludSa.Ventas.Nucleo;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa Core (Casos de Uso con sus puertos de entrada)
    /// </summary>
    public static IServiceCollection AgregarNucleoVentas(this IServiceCollection services)
    {
        // Casos de uso de Certificado (con puerto de entrada)
        services.AddScoped<IGenerarCertificadoCasoDeUso, GenerarCertificadoCasoDeUso>();

        // Casos de uso de Digitalización (con puerto de entrada)
        services.AddScoped<ICargarCertificadoFirmadoCasoDeUso, CargarCertificadoFirmadoCasoDeUso>();
        services.AddScoped<IConsultarEstadoCertificadoCasoDeUso, ConsultarEstadoCertificadoCasoDeUso>();

        return services;
    }
}

