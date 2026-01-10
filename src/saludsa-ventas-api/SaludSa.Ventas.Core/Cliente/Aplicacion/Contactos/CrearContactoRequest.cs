namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;

/// <summary>
/// Request para crear un nuevo contacto
/// </summary>
public record CrearContactoRequest(
    Guid IdClientes,
    string Identificacion,
    string Nombres,
    string Apellidos,
    string Correo,
    string Telefono1,
    string? Telefono2 = null,
    string? Telefono3 = null);
