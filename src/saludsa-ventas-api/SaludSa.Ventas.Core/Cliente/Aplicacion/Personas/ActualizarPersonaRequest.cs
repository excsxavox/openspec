namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;

/// <summary>
/// Request para actualizar una persona existente
/// </summary>
public record ActualizarPersonaRequest(
    Guid IdPersonas,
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
