namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Dependencias agrupadas de servicios de CustomerSupport usados por la ficha del cliente (incidentes, control de calidad, citas).
/// </summary>
public interface IDependenciasServiciosCustomerSupportFichaCliente
{
    /// <summary>
    /// Servicio de incidentes desde CustomerSupport API.
    /// </summary>
    IServicioIncidentesCustomerSupport Incidentes { get; }

    /// <summary>
    /// Servicio de control de calidad desde CustomerSupport API.
    /// </summary>
    IServicioControlCalidadCustomerSupport ControlCalidad { get; }

    /// <summary>
    /// Servicio de citas desde CustomerSupport API.
    /// </summary>
    IServicioCitasCustomerSupport Citas { get; }
}
