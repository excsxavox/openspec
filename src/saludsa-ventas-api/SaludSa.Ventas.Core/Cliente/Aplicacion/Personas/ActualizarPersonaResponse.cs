namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;

/// <summary>
/// Response al actualizar una persona
/// </summary>
public record ActualizarPersonaResponse(
    Guid IdPersonas,
    string NumeroIdentificacion,
    string Nombres,
    string Apellidos,
    DateTime FechaModificacion);
