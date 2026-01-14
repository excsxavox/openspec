using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;

/// <summary>
/// DTO de interviniente completo con todas sus relaciones para consultas
/// (Renombrado de Persona para mejor entendimiento de negocio)
/// </summary>
public record IntervinienteCompletaDto(
    IntervinienteDto Interviniente,
    ClienteDto? Cliente,
    List<ContactoDto> Contactos);
