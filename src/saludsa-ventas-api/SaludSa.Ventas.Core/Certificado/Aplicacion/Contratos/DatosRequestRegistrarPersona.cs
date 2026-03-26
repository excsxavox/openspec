using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

/// <summary>
/// Datos para construir request de registrar persona
/// </summary>
public sealed record DatosRequestRegistrarPersona(
    DatosCliente DatosTitular,
    int GeneroId,
    DatosUbicacionAffinity DatosUbicacion,
    DatosVendedorZonaAffinity DatosVendedorZona,
    Interviniente IntervinienteTitular,
    DatosContactoAffinity DatosContacto,
    int IdPlan,
    DatosMetodoPagoAffinity DatosMetodoPago,
    int DetailPlanIdAffinity,
    long IdTipoPago,
    long IdTipoCliente,
    DatosCliente? DatosContratante = null,
    Interviniente? IntervinienteContratante = null,
    int? GeneroIdContratante = null,
    DatosUbicacionAffinity? DatosUbicacionContratante = null,
    DatosContactoAffinity? DatosContactoContratante = null,
    string? CodigoIdentificacionTitular = null,
    string? CodigoIdentificacionContratante = null,
    /// <summary>
    /// true para venta digital (has_digital_acceptance en Affinity), false para venta en oficina.
    /// </summary>
    bool AceptacionDigital = false);
