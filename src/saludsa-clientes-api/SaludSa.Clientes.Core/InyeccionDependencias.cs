using Microsoft.Extensions.DependencyInjection;

namespace SaludSa.Clientes.Core;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa Core (Casos de Uso con sus puertos de entrada)
    /// </summary>
    public static IServiceCollection AgregarNucleoClientes(this IServiceCollection services)
    {
        // Casos de uso se agregarán aquí cuando se implementen
        return services;
    }
}
