namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;

/// <summary>
/// Request para actualizar un contacto existente
/// </summary>
public record ActualizarContactoRequest(
    Guid IdContactos,
    string IdCatTipoContacto,  // Catálogo: TipoContacto (Contacto, Representante Legal)
    string Identificacion,
    string Nombres,
    string Apellidos,
    string Correo,
    string Telefonos);  // Renombrado de Telefono1
