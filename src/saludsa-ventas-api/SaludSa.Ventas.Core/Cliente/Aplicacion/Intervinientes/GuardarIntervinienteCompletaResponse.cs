using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;

/// <summary>
/// Response de interviniente completo con todas sus relaciones
/// (Renombrado de Persona para mejor entendimiento de negocio)
/// </summary>
public record GuardarIntervinienteCompletaResponse(
    IntervinienteDto Interviniente,
    ClienteDto? Cliente,
    List<ContactoDto> Contactos,
    List<MetodoPagoClienteDto> MetodosPago);
