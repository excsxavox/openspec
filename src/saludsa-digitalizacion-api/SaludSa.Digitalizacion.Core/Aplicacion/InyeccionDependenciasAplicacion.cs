using Microsoft.Extensions.DependencyInjection;
using SaludSa.Digitalizacion.Core.Aplicacion.CasosDeUso;
using SaludSa.Digitalizacion.Core.Aplicacion.Servicios;
using SaludSa.Digitalizacion.Core.Puertos.Entrada;

namespace SaludSa.Digitalizacion.Core.Aplicacion;

/// <summary>
/// Configuración de inyección de dependencias para la capa de Aplicación
/// </summary>
public static class InyeccionDependenciasAplicacion
{
    /// <summary>
    /// Registra los servicios de aplicación
    /// </summary>
    public static IServiceCollection AgregarAplicacionDigitalizacion(
        this IServiceCollection services)
    {
        // Servicios de aplicación
        services.AddScoped<IServicioAutorizacionDigitalizacion, ServicioAutorizacionDigitalizacion>();

        // Casos de uso
        services.AddScoped<BuscarRegistrosCasoDeUso>();
        services.AddScoped<CargarDocumentosCasoDeUso>();
        services.AddScoped<ListarDocumentosCasoDeUso>();
        services.AddScoped<EliminarDocumentosCasoDeUso>();
        services.AddScoped<DescargarDocumentosCasoDeUso>();

        return services;
    }
}
