using Microsoft.Extensions.DependencyInjection;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Servicios;

namespace SaludSa.Catalogos.Nucleo;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa Core (Casos de Uso con sus puertos de entrada)
    /// Todos los casos de uso se registran con sus interfaces (puertos de entrada)
    /// </summary>
    public static IServiceCollection AgregarNucleoCatalogos(this IServiceCollection services)
    {
        // Casos de uso - Affinity/Redis (lectura)
        services.AddScoped<IPrecargarCatalogosCasoDeUso, PrecargarCatalogosCasoDeUso>();
        services.AddScoped<IObtenerCatalogoDinamicoCasoDeUso, ObtenerCatalogoDinamicoCasoDeUso>();
        services.AddScoped<IObtenerEmpresasCasoDeUso, ObtenerEmpresasCasoDeUso>();
        services.AddScoped<IObtenerCatalogoPorClaveGrpcCasoDeUso, ObtenerCatalogoPorClaveGrpcCasoDeUso>();
        services.AddScoped<IObtenerGruposProductoCasoDeUso, ObtenerGruposProductoCasoDeUso>();
        services.AddScoped<IObtenerProductosCasoDeUso, ObtenerProductosCasoDeUso>();
        services.AddScoped<IObtenerPlanesCasoDeUso, ObtenerPlanesCasoDeUso>();
        services.AddScoped<IObtenerPlanesConPreciosCasoDeUso, ObtenerPlanesConPreciosCasoDeUso>();

        // Casos de uso CRUD - Catálogos
        services.AddScoped<IObtenerCatalogoCasoDeUso, ObtenerCatalogoCasoDeUso>();
        services.AddScoped<IObtenerTodosCatalogosCasoDeUso, ObtenerTodosCatalogosCasoDeUso>();
        services.AddScoped<ICrearCatalogoCasoDeUso, CrearCatalogoCasoDeUso>();
        services.AddScoped<IActualizarCatalogoCasoDeUso, ActualizarCatalogoCasoDeUso>();
        services.AddScoped<IEliminarCatalogoCasoDeUso, EliminarCatalogoCasoDeUso>();
        services.AddScoped<IObtenerCatalogoDetallesCasoDeUso, ObtenerCatalogoDetallesCasoDeUso>();
        services.AddScoped<IObtenerCatalogoDetallePorIdCasoDeUso, ObtenerCatalogoDetallePorIdCasoDeUso>();

        // Casos de uso CRUD - Catálogos Detalles
        services.AddScoped<ICrearCatalogoDetalleCasoDeUso, CrearCatalogoDetalleCasoDeUso>();
        services.AddScoped<IObtenerDetallesPorMaestroCasoDeUso, ObtenerDetallesPorMaestroCasoDeUso>();
        services.AddScoped<IObtenerDetallesPorNivelCasoDeUso, ObtenerDetallesPorNivelCasoDeUso>();
        services.AddScoped<IObtenerDetallesPorCodigoMaestroCasoDeUso, ObtenerDetallesPorCodigoMaestroCasoDeUso>();

        // Casos de uso - Affinity/Ventas (escritura)
        services.AddScoped<IRegistrarPersonaCasoDeUso, RegistrarPersonaCasoDeUso>();
        services.AddScoped<IRegistrarPropiedadCasoDeUso, RegistrarPropiedadCasoDeUso>();
        services.AddScoped<IObtenerPlantillasCertificadoCasoDeUso, ObtenerPlantillasCertificadoCasoDeUso>();

        // Registrar servicios de agrupación (reduce parámetros del constructor)
        services.AddScoped<CatalogoCasosDeUsoConsultas>();
        services.AddScoped<CatalogoCasosDeUsoRegistros>();
        services.AddScoped<CatalogoCasosDeUsoAgrupados>();
        services.AddScoped<CatalogoServiciosInfraestructuraAgrupados>();

        return services;
    }
}




