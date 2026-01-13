using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;

/// <summary>
/// Response de persona completa con todas sus relaciones
/// </summary>
public record GuardarPersonaCompletaResponse(
    PersonaDto Persona,
    ClienteDto? Cliente,
    List<ContactoDto> Contactos,
    List<MetodoPagoClienteDto> MetodosPago);
