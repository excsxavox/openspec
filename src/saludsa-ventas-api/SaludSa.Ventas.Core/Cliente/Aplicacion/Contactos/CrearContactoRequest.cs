namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;

/// <summary>
/// Request para crear un nuevo contacto
/// </summary>
public record CrearContactoRequest(
    Guid IdClientes,
    string IdCatTipoContacto,  // Catálogo: TipoContacto (Contacto, Representante Legal)
    string Identificacion,
    string Nombres,
    string Apellidos,
    string Correo,
    string Telefonos);  // Renombrado de Telefono1
