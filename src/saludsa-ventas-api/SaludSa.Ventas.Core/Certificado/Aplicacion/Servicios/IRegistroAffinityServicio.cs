using ClienteEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Servicio para registrar en Affinity
/// </summary>
public interface IRegistroAffinityServicio
{
    /// <summary>
    /// Registra en Affinity según el tipo de plan (persona o bienes).
    /// </summary>
    /// <param name="hasDigitalAcceptance">true = venta digital (has_digital_acceptance en Affinity), false = venta en oficina. Si null, se usa false.</param>
    /// <returns>NumeroCertificado, IdContratoAffinity, IdEstadoAffinity (contract_status_id)</returns>
    Task<(string? numeroCertificado, long? idContratoAffinity, int? idEstadoAffinity)> RegistrarEnAffinitySegunTipoAsync(
        bool esPersona,
        Venta venta,
        DatosRegistroAffinity datosRegistro,
        bool? hasDigitalAcceptance = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Registra una persona en Affinity.
    /// </summary>
    /// <param name="aceptacionDigital">true = has_digital_acceptance en Affinity (venta digital), false = venta en oficina.</param>
    /// <param name="usarCuentaPorDefectoSiSinMetodoPagoNomina">
    /// true = si no hay método de pago, envía tipo cuenta y número placeholder para registro (Familia Protegida Nómina).
    /// </param>
    /// <returns>NumeroCertificado, ContractId, IdEstadoAffinity (contract_status_id)</returns>
    Task<(string? NumeroCertificado, long? ContractId, int? IdEstadoAffinity)> RegistrarPersonaEnAffinityAsync(
        Venta venta,
        DatosCliente datosTitular,
        Interviniente? intervinienteFacturacion,
        ClienteEntity? clienteTitular,
        MetodoPagoCliente? metodoPagoActivo,
        bool aceptacionDigital = false,
        bool usarCuentaPorDefectoSiSinMetodoPagoNomina = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Registra bienes en Affinity
    /// </summary>
    /// <returns>NumeroCertificado, ContratoId, IdEstadoAffinity (contract_status_id)</returns>
    Task<(string? NumeroCertificado, long? ContratoId, int? IdEstadoAffinity)> RegistrarBienesEnAffinityAsync(
        Venta venta,
        DatosCliente datosTitular,
        Interviniente? intervinienteFacturacion,
        ClienteEntity? clienteTitular,
        MetodoPagoCliente? metodoPagoActivo,
        CancellationToken cancellationToken = default);
}
