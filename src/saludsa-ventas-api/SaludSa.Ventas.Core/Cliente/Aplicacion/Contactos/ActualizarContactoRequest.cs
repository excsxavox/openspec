namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;

/// <summary>
/// Request para actualizar un contacto existente
/// </summary>
public record ActualizarContactoRequest(
    Guid IdContactos,
    string Identificacion,
    string Nombres,
    string Apellidos,
    string Correo,
    string Telefono1,
    string? Telefono2 = null,
    string? Telefono3 = null);
