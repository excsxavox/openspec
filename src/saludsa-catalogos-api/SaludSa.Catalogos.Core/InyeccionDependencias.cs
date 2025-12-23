using Microsoft.Extensions.DependencyInjection;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

namespace SaludSa.Catalogos.Nucleo;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa Core (Casos de Uso con sus puertos de entrada)
    /// </summary>
    public static IServiceCollection AgregarNucleoCatalogos(this IServiceCollection services)
    {
        // Casos de uso - Affinity/Redis (con puertos de entrada)
        services.AddScoped<IPrecargarCatalogosCasoDeUso, PrecargarCatalogosCasoDeUso>();
        services.AddScoped<ObtenerCatalogoCasoDeUso>();
        services.AddScoped<IObtenerCatalogoDinamicoCasoDeUso, ObtenerCatalogoDinamicoCasoDeUso>();
        services.AddScoped<IObtenerCatalogoPorClaveGrpcCasoDeUso, ObtenerCatalogoPorClaveGrpcCasoDeUso>();

        // Casos de uso CRUD - Catálogos Maestros (con puertos de entrada)
        services.AddScoped<ObtenerCatalogoMaestroCasoDeUso>();
        services.AddScoped<IObtenerTodosCatalogosMaestrosCasoDeUso, ObtenerTodosCatalogosMaestrosCasoDeUso>();
        services.AddScoped<CrearCatalogoMaestroCasoDeUso>();
        services.AddScoped<ActualizarCatalogoMaestroCasoDeUso>();
        services.AddScoped<EliminarCatalogoMaestroCasoDeUso>();

        // Casos de uso CRUD - Catálogos Detalles
        services.AddScoped<CrearCatalogoDetalleCasoDeUso>();

        // Casos de uso especializados (con puertos de entrada)
        services.AddScoped<ObtenerCatalogoDetallesCasoDeUso>();
        services.AddScoped<IObtenerGruposProductoCasoDeUso, ObtenerGruposProductoCasoDeUso>();

        return services;
    }
}


