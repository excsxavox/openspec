using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

/// <summary>
/// Entidad que representa un contacto según el esquema Clientes_Contactos
/// </summary>
public class Contacto : EntidadAuditable
{
    public Guid IdContactos { get; private set; }
    public Guid IdClientes { get; private set; }
    public string IdCatTipoContacto { get; private set; } = string.Empty; // Catálogo: TipoContacto (Contacto, Representante Legal)
    public string Identificacion { get; private set; } = string.Empty;
    public string Nombres { get; private set; } = string.Empty;
    public string Apellidos { get; private set; } = string.Empty;
    public string Correo { get; private set; } = string.Empty;
    public string Telefonos { get; private set; } = string.Empty; // Renombrado de Telefono1

    // Navegación
    public Cliente Cliente { get; private set; } = null!;

    // Constructor privado para Entity Framework
    private Contacto() { }

    /// <summary>
    /// Constructor para crear un nuevo contacto
    /// </summary>
    public Contacto(
        Guid idClientes,
        string idCatTipoContacto,
        string identificacion,
        string nombres,
        string apellidos,
        string correo,
        string telefonos,
        string usuarioAuditoria)
    {
        if (idClientes == Guid.Empty)
            throw new ArgumentException("El IdClientes no puede ser vacío", nameof(idClientes));
        if (string.IsNullOrWhiteSpace(idCatTipoContacto))
            throw new ArgumentException("El IdCatTipoContacto es requerido", nameof(idCatTipoContacto));
        if (string.IsNullOrWhiteSpace(identificacion))
            throw new ArgumentException("La identificación es requerida", nameof(identificacion));
        if (string.IsNullOrWhiteSpace(nombres))
            throw new ArgumentException("Los nombres son requeridos", nameof(nombres));
        if (string.IsNullOrWhiteSpace(apellidos))
            throw new ArgumentException("Los apellidos son requeridos", nameof(apellidos));
        if (string.IsNullOrWhiteSpace(correo))
            throw new ArgumentException("El correo es requerido", nameof(correo));
        if (string.IsNullOrWhiteSpace(telefonos))
            throw new ArgumentException("El teléfono es requerido", nameof(telefonos));

        IdContactos = Guid.NewGuid();
        IdClientes = idClientes;
        IdCatTipoContacto = idCatTipoContacto;
        Identificacion = identificacion.Trim();
        Nombres = nombres.Trim();
        Apellidos = apellidos.Trim();
        Correo = correo.Trim();
        Telefonos = telefonos.Trim();

        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza los datos del contacto
    /// </summary>
    public void Actualizar(
        string idCatTipoContacto,
        string identificacion,
        string nombres,
        string apellidos,
        string correo,
        string telefonos,
        string usuarioAuditoria)
    {
        if (string.IsNullOrWhiteSpace(idCatTipoContacto))
            throw new ArgumentException("El IdCatTipoContacto es requerido", nameof(idCatTipoContacto));
        if (string.IsNullOrWhiteSpace(identificacion))
            throw new ArgumentException("La identificación es requerida", nameof(identificacion));
        if (string.IsNullOrWhiteSpace(nombres))
            throw new ArgumentException("Los nombres son requeridos", nameof(nombres));
        if (string.IsNullOrWhiteSpace(apellidos))
            throw new ArgumentException("Los apellidos son requeridos", nameof(apellidos));
        if (string.IsNullOrWhiteSpace(correo))
            throw new ArgumentException("El correo es requerido", nameof(correo));
        if (string.IsNullOrWhiteSpace(telefonos))
            throw new ArgumentException("El teléfono es requerido", nameof(telefonos));

        IdCatTipoContacto = idCatTipoContacto;
        Identificacion = identificacion.Trim();
        Nombres = nombres.Trim();
        Apellidos = apellidos.Trim();
        Correo = correo.Trim();
        Telefonos = telefonos.Trim();

        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Realiza soft delete del contacto
    /// </summary>
    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }
}
