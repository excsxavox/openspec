namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;

/// <summary>
/// Request para crear una nueva persona
/// </summary>
public record CrearPersonaRequest(
    string IdCatTipoIdentificacion,
    string NumeroIdentificacion,
    string Nombres,
    string Apellidos,
    string IdCatProvincia,
    string IdCatCiudad,
    string Direccion,
    string Telefono,
    string? Celular = null,
    string CorreoElectronico = "");
