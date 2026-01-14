namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;

/// <summary>
/// Response al crear una persona
/// </summary>
public record CrearPersonaResponse(
    Guid IdPersonas,
    string? NumeroIdentificacion,  // Opcional (solo requerido para contratante)
    string Nombres,
    string Apellidos,
    DateTime FechaCreacion);
