using Microsoft.Extensions.DependencyInjection;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.CasosDeUso;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Puertos;

namespace SaludSa.Digitalizacion.Nucleo;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa Core (Casos de Uso con sus puertos de entrada)
    /// </summary>
    public static IServiceCollection AgregarNucleoDigitalizacion(this IServiceCollection services)
    {
        // Casos de uso
        services.AddScoped<ICrearBlobCasoDeUso, CrearBlobCasoDeUso>();
        services.AddScoped<IEliminarBlobCasoDeUso, EliminarBlobCasoDeUso>();
        services.AddScoped<IReemplazarBlobCasoDeUso, ReemplazarBlobCasoDeUso>();
        services.AddScoped<IObtenerBlobCasoDeUso, ObtenerBlobCasoDeUso>();
        services.AddScoped<ICrearEstructuraCarpetasDigitalizacionCasoDeUso, CrearEstructuraCarpetasDigitalizacionCasoDeUso>();
        services.AddScoped<IMoverBlobDigitalizacionCasoDeUso, MoverBlobDigitalizacionCasoDeUso>();

        return services;
    }
}
