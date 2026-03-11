using Microsoft.Extensions.DependencyInjection;
using SaludSa.ConexionExterna.Core.Aplicacion.Config;
using SaludSa.ConexionExterna.Core.Aplicacion.MotorReglas.Puertos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;
using SaludSa.ConexionExterna.Infraestructura.Clientes;

namespace SaludSa.ConexionExterna.Infraestructura;

/// <summary>
/// Configuración de inyección de dependencias para la capa Infraestructura.
/// </summary>
public static class InyeccionDependencias
{
    /// <summary>
    /// Registra los servicios de infraestructura para Conexión Externa.
    /// </summary>
    public static IServiceCollection AgregarInfraestructuraConexionExterna(this IServiceCollection services)
    {
        services.AddHttpClient("ConexionExterna", client =>
        {
            client.DefaultRequestHeaders.Add("User-Agent", "SaludSa-ConexionExterna/1.0");
        });

        services.AddHttpClient("MotorReglas");

        services.AddScoped<IClienteHttpExterno, ClienteHttpExternoServicio>();
        services.AddScoped<IMotorReglasCliente, MotorReglasClienteAdapter>();
        return services;
    }
}
