namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;

/// <summary>
/// DTO de persona para respuestas
/// </summary>
public record PersonaDto(
    Guid IdPersonas,
    Guid IdCompania,
    string IdCatTipoIdentificacion,
    string? NumeroIdentificacion,  // Opcional (solo requerido para contratante)
    string Nombres,
    string Apellidos,
    string IdCatProvincia,
    string IdCatCiudad,
    string Direccion,
    string Telefono,
    string? Celular,
    string CorreoElectronico,
    bool Activo,
    DateTime FechaCreacion,
    DateTime? FechaModificacion,
    string UsuarioCreacion,
    string? UsuarioModificacion);
