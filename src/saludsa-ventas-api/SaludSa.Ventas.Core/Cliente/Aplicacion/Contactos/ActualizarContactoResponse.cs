namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;

/// <summary>
/// Response para actualizar un contacto
/// </summary>
public record ActualizarContactoResponse(
    Guid IdContactos,
    DateTime? FechaModificacion);
