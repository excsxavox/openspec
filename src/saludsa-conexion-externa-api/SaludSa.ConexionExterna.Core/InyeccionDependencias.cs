using Microsoft.Extensions.DependencyInjection;
using SaludSa.ConexionExterna.Core.Aplicacion.CasosDeUso;
using SaludSa.ConexionExterna.Core.Aplicacion.MotorReglas.CasosDeUso;
using SaludSa.ConexionExterna.Core.Aplicacion.MotorReglas.Puertos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Core;

/// <summary>
/// Configuración de inyección de dependencias para la capa Core.
/// </summary>
public static class InyeccionDependencias
{
    /// <summary>
    /// Registra los casos de uso del dominio Conexión Externa.
    /// </summary>
    public static IServiceCollection AgregarNucleoConexionExterna(this IServiceCollection services)
    {
        services.AddScoped<IEjecutarLlamadaExternaCasoDeUso, EjecutarLlamadaExternaCasoDeUso>();
        services.AddScoped<IObtenerDependientesAffinityCasoDeUso, ObtenerDependientesAffinityCasoDeUso>();
        services.AddScoped<IObtenerPagosInstalmentosAffinityCasoDeUso, ObtenerPagosInstalmentosAffinityCasoDeUso>();
        services.AddScoped<IObtenerProductosRequerimientoAffinityCasoDeUso, ObtenerProductosRequerimientoAffinityCasoDeUso>();
        services.AddScoped<IGenerarRequerimientoAffinityCasoDeUso, GenerarRequerimientoAffinityCasoDeUso>();
        services.AddScoped<IObtenerCancelacionesCustomerSupportCasoDeUso, ObtenerCancelacionesCustomerSupportCasoDeUso>();
        services.AddScoped<IObtenerIncidentesCustomerSupportCasoDeUso, ObtenerIncidentesCustomerSupportCasoDeUso>();
        services.AddScoped<IObtenerControlCalidadCustomerSupportCasoDeUso, ObtenerControlCalidadCustomerSupportCasoDeUso>();
        services.AddScoped<IObtenerCitasCustomerSupportCasoDeUso, ObtenerCitasCustomerSupportCasoDeUso>();
        services.AddScoped<IObtenerCustomerServiceCustomerSupportCasoDeUso, ObtenerCustomerServiceCustomerSupportCasoDeUso>();
        services.AddScoped<IObtenerWelcomeCampaignCustomerSupportCasoDeUso, ObtenerWelcomeCampaignCustomerSupportCasoDeUso>();
        services.AddScoped<IObtenerNombreArchivoDigitalizacionCasoDeUso, ObtenerNombreArchivoDigitalizacionCasoDeUso>();
        services.AddScoped<IObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso, ObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso>();
        services.AddScoped<IObtenerCustomerServiceCustomerSupportCasoDeUso, ObtenerCustomerServiceCustomerSupportCasoDeUso>();
        services.AddScoped<IObtenerWelcomeCampaignCustomerSupportCasoDeUso, ObtenerWelcomeCampaignCustomerSupportCasoDeUso>();
        services.AddScoped<IObtenerComplaintCustomerSupportCasoDeUso, ObtenerComplaintCustomerSupportCasoDeUso>();
        services.AddScoped<ICrearSolicitudAsistenciaCustomerSupportCasoDeUso, CrearSolicitudAsistenciaCustomerSupportCasoDeUso>();
        services.AddScoped<ICalcularIncentivoPorReglaCasoDeUso, CalcularIncentivoPorReglaCasoDeUso>();
        return services;
    }
}
