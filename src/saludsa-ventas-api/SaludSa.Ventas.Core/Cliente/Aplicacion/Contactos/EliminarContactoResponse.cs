namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;

/// <summary>
/// Response para eliminar un contacto
/// </summary>
public record EliminarContactoResponse(
    Guid IdContactos,
    DateTime FechaEliminacion);
