using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Seguridad.Core.ProteccionDatos.Dominio.Repositorios;
using SaludSa.Seguridad.Core.ProteccionDatos.Dominio.Servicios;
using SaludSa.Seguridad.Infraestructura.Repositorios;
using SaludSa.Seguridad.Infraestructura.Servicios;

namespace SaludSa.Seguridad.Infraestructura;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa de Infraestructura
    /// </summary>
    public static IServiceCollection AgregarInfraestructuraSeguridad(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Registrar servicios de dominio
        services.AddScoped<IServicioProteccionDatos, ServicioProteccionDatos>();

        // Registrar repositorios
        services.AddScoped<IDatoSensibleRepositorio, DatoSensibleRepositorio>();

        return services;
    }
}