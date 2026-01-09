namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;

/// <summary>
/// Response con lista de personas (puede ser paginada o no)
/// </summary>
public record ConsultarPersonasResponse(
    List<PersonaDto> Personas);
