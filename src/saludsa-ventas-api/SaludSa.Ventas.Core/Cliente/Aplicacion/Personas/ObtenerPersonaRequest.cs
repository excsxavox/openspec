namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;

/// <summary>
/// Request para obtener una persona por ID
/// </summary>
public record ObtenerPersonaRequest(
    Guid IdPersona);
