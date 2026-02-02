using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Infraestructura.Servicios.Datos;

/// <summary>
/// Datos para construir request de registrar persona
/// </summary>
internal sealed record DatosRequestRegistrarPersona(
    DatosCliente DatosTitular,
    int GeneroId,
    DatosUbicacionAffinity DatosUbicacion,
    DatosVendedorZonaAffinity DatosVendedorZona,
    Interviniente IntervinienteTitular,
    DatosContactoAffinity DatosContacto,
    int IdPlan,
    DatosMetodoPagoAffinity DatosMetodoPago,
    int DetailPlanIdAffinity,
    int IdTipoPago,
    int IdTipoCliente,
    DatosCliente? DatosContratante,
    Interviniente? IntervinienteContratante,
    int? GeneroIdContratante,
    DatosUbicacionAffinity? DatosUbicacionContratante,
    DatosContactoAffinity? DatosContactoContratante,
    string? CodigoIdentificacionTitular,
    string? CodigoIdentificacionContratante);
