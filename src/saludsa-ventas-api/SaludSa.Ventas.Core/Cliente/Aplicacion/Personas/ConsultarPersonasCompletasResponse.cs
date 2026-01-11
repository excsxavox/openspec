using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;

/// <summary>
/// DTO de persona completa con todas sus relaciones para consultas
/// </summary>
public record PersonaCompletaDto(
    PersonaDto Persona,
    ClienteDto? Cliente,
    List<ContactoDto> Contactos);
