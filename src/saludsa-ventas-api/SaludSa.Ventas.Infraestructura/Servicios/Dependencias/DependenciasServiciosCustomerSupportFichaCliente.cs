using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

/// <summary>
/// Dependencias agrupadas de servicios de CustomerSupport para la ficha del cliente (reduce parámetros del constructor).
/// </summary>
public class DependenciasServiciosCustomerSupportFichaCliente : IDependenciasServiciosCustomerSupportFichaCliente
{
    /// <inheritdoc />
    public IServicioIncidentesCustomerSupport Incidentes { get; }

    /// <inheritdoc />
    public IServicioControlCalidadCustomerSupport ControlCalidad { get; }

    /// <inheritdoc />
    public IServicioCitasCustomerSupport Citas { get; }

    /// <inheritdoc />
    public IServicioCustomerServiceCustomerSupport CustomerService { get; }

    /// <inheritdoc />
    public IServicioWelcomeCampaignCustomerSupport WelcomeCampaign { get; }

    /// <summary>
    /// Inicializa una nueva instancia con los servicios de CustomerSupport.
    /// </summary>
    public DependenciasServiciosCustomerSupportFichaCliente(
        IServicioIncidentesCustomerSupport incidentes,
        IServicioControlCalidadCustomerSupport controlCalidad,
        IServicioCitasCustomerSupport citas,
        IServicioCustomerServiceCustomerSupport customerService,
        IServicioWelcomeCampaignCustomerSupport welcomeCampaign)
    {
        Incidentes = incidentes ?? throw new ArgumentNullException(nameof(incidentes));
        ControlCalidad = controlCalidad ?? throw new ArgumentNullException(nameof(controlCalidad));
        Citas = citas ?? throw new ArgumentNullException(nameof(citas));
        CustomerService = customerService ?? throw new ArgumentNullException(nameof(customerService));
        WelcomeCampaign = welcomeCampaign ?? throw new ArgumentNullException(nameof(welcomeCampaign));
    }
}
