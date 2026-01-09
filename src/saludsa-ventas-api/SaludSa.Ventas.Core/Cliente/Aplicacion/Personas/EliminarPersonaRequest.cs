namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;

/// <summary>
/// Request para eliminar (soft delete) una persona
/// </summary>
public record EliminarPersonaRequest(
    Guid IdPersona);
