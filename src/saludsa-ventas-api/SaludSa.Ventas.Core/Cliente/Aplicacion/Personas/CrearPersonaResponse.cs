namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;

/// <summary>
/// Response al crear una persona
/// </summary>
public record CrearPersonaResponse(
    Guid IdPersonas,
    string NumeroIdentificacion,
    string Nombres,
    string Apellidos,
    DateTime FechaCreacion);
