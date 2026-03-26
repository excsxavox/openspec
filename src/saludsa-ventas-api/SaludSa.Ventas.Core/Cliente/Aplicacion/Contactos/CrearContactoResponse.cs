namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;

/// <summary>
/// Response para crear un contacto
/// </summary>
public record CrearContactoResponse(
    Guid IdContactos,
    Guid IdClientes,
    DateTime? FechaCreacion);
