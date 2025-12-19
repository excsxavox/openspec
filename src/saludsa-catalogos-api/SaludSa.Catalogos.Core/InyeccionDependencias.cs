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
        // Casos de uso existentes (Affinity/Redis)
        services.AddScoped<PrecargarCatalogosCasoDeUso>();
        services.AddScoped<ObtenerCatalogoCasoDeUso>();

        // Casos de uso CRUD - Catálogos Maestros
        services.AddScoped<ObtenerCatalogoMaestroCasoDeUso>();
        services.AddScoped<CrearCatalogoMaestroCasoDeUso>();
        services.AddScoped<ActualizarCatalogoMaestroCasoDeUso>();
        services.AddScoped<EliminarCatalogoMaestroCasoDeUso>();

        // Casos de uso CRUD - Catálogos Detalles
        services.AddScoped<CrearCatalogoDetalleCasoDeUso>();

        // Caso de uso especializado
        services.AddScoped<ObtenerCatalogoCompletoConDetallesCasoDeUso>();

        return services;
    }
}


