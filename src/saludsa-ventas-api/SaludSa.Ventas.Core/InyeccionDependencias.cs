using Microsoft.Extensions.DependencyInjection;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Nucleo;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa Core (Casos de Uso con sus puertos de entrada)
    /// </summary>
    public static IServiceCollection AgregarNucleoVentas(this IServiceCollection services)
    {
        // Casos de uso de Certificado (con puerto de entrada)
        services.AddScoped<IGenerarCertificadoCasoDeUso, GenerarCertificadoCasoDeUso>();
        services.AddScoped<ICambiarEstadoVentaCasoDeUso, CambiarEstadoVentaCasoDeUso>();

        services.AddScoped<IConsultarVentasPendientesCasoDeUso, ConsultarVentasPendientesCasoDeUso>();
        services.AddScoped<IReabrirVentaPendienteCasoDeUso, ReabrirVentaPendienteCasoDeUso>();
        services.AddScoped<IConsultarVentasRealizadasCasoDeUso, ConsultarVentasRealizadasCasoDeUso>();
        
        // Casos de uso de Métodos de Pago
        services.AddScoped<IConsultarMetodosPagoCasoDeUso, ConsultarMetodosPagoCasoDeUso>();
        services.AddScoped<IAgregarMetodoPagoCasoDeUso, AgregarMetodoPagoCasoDeUso>();

        // Casos de uso de Digitalizaci�n (con puerto de entrada)
        services.AddScoped<ICargarCertificadoFirmadoCasoDeUso, CargarCertificadoFirmadoCasoDeUso>();
        services.AddScoped<IConsultarEstadoCertificadoCasoDeUso, ConsultarEstadoCertificadoCasoDeUso>();

        return services;
    }
}

