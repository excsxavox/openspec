namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;

/// <summary>
/// Request para actualizar una persona existente
/// </summary>
public record ActualizarPersonaRequest(
    Guid IdPersonas,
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
