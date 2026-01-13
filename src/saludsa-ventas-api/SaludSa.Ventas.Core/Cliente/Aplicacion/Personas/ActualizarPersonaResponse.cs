namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;

/// <summary>
/// Response al actualizar una persona
/// </summary>
public record ActualizarPersonaResponse(
    Guid IdPersonas,
    string? NumeroIdentificacion,  // Opcional (solo requerido para contratante)
    string Nombres,
    string Apellidos,
    DateTime FechaModificacion);
