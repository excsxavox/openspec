namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;

/// <summary>
/// Request para obtener un contacto por ID
/// </summary>
public record ObtenerContactoRequest(
    Guid IdContactos);
