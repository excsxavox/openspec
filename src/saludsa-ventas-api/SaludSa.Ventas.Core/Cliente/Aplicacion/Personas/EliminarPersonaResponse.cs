namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;

/// <summary>
/// Response al eliminar una persona
/// </summary>
public record EliminarPersonaResponse(
    Guid IdPersonas,
    DateTime FechaEliminacion);
