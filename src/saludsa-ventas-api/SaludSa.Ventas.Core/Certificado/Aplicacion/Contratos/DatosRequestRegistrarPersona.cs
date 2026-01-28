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
    DatosMetodoPagoAffinity DatosMetodoPago);
