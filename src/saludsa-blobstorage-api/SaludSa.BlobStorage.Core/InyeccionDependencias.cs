using Microsoft.Extensions.DependencyInjection;
using SaludSa.BlobStorage.Nucleo.BlobStorage.Aplicacion.CasosDeUso;
using SaludSa.BlobStorage.Nucleo.BlobStorage.Aplicacion.Puertos;

namespace SaludSa.BlobStorage.Nucleo;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa Core (Casos de Uso con sus puertos de entrada)
    /// </summary>
    public static IServiceCollection AgregarNucleoBlobStorage(this IServiceCollection services)
    {
        // Casos de uso
        services.AddScoped<ICrearBlobCasoDeUso, CrearBlobCasoDeUso>();
        services.AddScoped<IEliminarBlobCasoDeUso, EliminarBlobCasoDeUso>();
        services.AddScoped<IReemplazarBlobCasoDeUso, ReemplazarBlobCasoDeUso>();
        services.AddScoped<IObtenerBlobCasoDeUso, ObtenerBlobCasoDeUso>();

        return services;
    }
}
