using Microsoft.Extensions.DependencyInjection;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

namespace SaludSa.Catalogos.Nucleo;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa Core (Casos de Uso)
    /// </summary>
    public static IServiceCollection AgregarNucleoCatalogos(this IServiceCollection services)
    {
        // Casos de uso
        services.AddScoped<PrecargarCatalogosCasoDeUso>();
        services.AddScoped<ObtenerCatalogoCasoDeUso>();

        return services;
    }
}


