namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;

/// <summary>
/// Request para eliminar (soft delete) un contacto
/// </summary>
public record EliminarContactoRequest(
    Guid IdContactos);
