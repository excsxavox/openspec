namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;

/// <summary>
/// Request para crear una nueva persona
/// </summary>
public record CrearPersonaRequest(
    Guid IdCatTipoIdentificacion,
    string NumeroIdentificacion,
    string Nombres,
    string Apellidos,
    Guid IdCatProvincia,
    Guid IdCatCiudad,
    string Direccion,
    string Telefono,
    string? Celular = null,
    string CorreoElectronico = "");
