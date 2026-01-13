using Microsoft.Extensions.DependencyInjection;
using SaludSa.Seguridad.Core.ProteccionDatos.Aplicacion.CasosDeUso;
using SaludSa.Seguridad.Core.ProteccionDatos.Aplicacion.Puertos;

namespace SaludSa.Seguridad.Nucleo;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa Core (Casos de Uso con sus puertos de entrada)
    /// </summary>
    public static IServiceCollection AgregarNucleoSeguridad(this IServiceCollection services)
    {
        // Casos de uso de Protección de Datos
        services.AddScoped<IEncriptarDatoSensibleCasoDeUso, EncriptarDatoSensibleCasoDeUso>();
        services.AddScoped<IDesencriptarDatoSensibleCasoDeUso, DesencriptarDatoSensibleCasoDeUso>();
        services.AddScoped<IRotarClavesCasoDeUso, RotarClavesCasoDeUso>();

        return services;
    }
}