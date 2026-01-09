namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;

/// <summary>
/// DTO de contacto para respuestas
/// </summary>
public record ContactoDto(
    Guid IdContactos,
    Guid IdClientes,
    string Identificacion,
    string Nombres,
    string Apellidos,
    string Correo,
    string Telefono1,
    string? Telefono2,
    string? Telefono3,
    bool Activo,
    DateTime FechaCreacion,
    DateTime? FechaModificacion,
    DateTime? FechaEliminacion,
    string UsuarioCreacion,
    string? UsuarioModificacion,
    string? UsuarioEliminacion);
