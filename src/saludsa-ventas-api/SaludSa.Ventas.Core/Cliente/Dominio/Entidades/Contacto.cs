using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

/// <summary>
/// Entidad que representa un contacto según el esquema Clientes_Contactos
/// </summary>
public class Contacto : EntidadAuditable
{
    public Guid IdContactos { get; private set; }
    public Guid IdClientes { get; private set; }
    public string Identificacion { get; private set; } = string.Empty;
    public string Nombres { get; private set; } = string.Empty;
    public string Apellidos { get; private set; } = string.Empty;
    public string Correo { get; private set; } = string.Empty;
    public string Telefono1 { get; private set; } = string.Empty;
    public string? Telefono2 { get; private set; }
    public string? Telefono3 { get; private set; }

    // Navegación
    public Cliente Cliente { get; private set; } = null!;

    // Constructor privado para Entity Framework
    private Contacto() { }

    /// <summary>
    /// Constructor para crear un nuevo contacto
    /// </summary>
    public Contacto(
        Guid idClientes,
        string identificacion,
        string nombres,
        string apellidos,
        string correo,
        string telefono1,
        string? telefono2,
        string? telefono3,
        string usuarioAuditoria)
    {
        if (idClientes == Guid.Empty)
            throw new ArgumentException("El IdClientes no puede ser vacío", nameof(idClientes));
        if (string.IsNullOrWhiteSpace(identificacion))
            throw new ArgumentException("La identificación es requerida", nameof(identificacion));
        if (string.IsNullOrWhiteSpace(nombres))
            throw new ArgumentException("Los nombres son requeridos", nameof(nombres));
        if (string.IsNullOrWhiteSpace(apellidos))
            throw new ArgumentException("Los apellidos son requeridos", nameof(apellidos));
        if (string.IsNullOrWhiteSpace(correo))
            throw new ArgumentException("El correo es requerido", nameof(correo));
        if (string.IsNullOrWhiteSpace(telefono1))
            throw new ArgumentException("El teléfono 1 es requerido", nameof(telefono1));

        IdContactos = Guid.NewGuid();
        IdClientes = idClientes;
        Identificacion = identificacion.Trim();
        Nombres = nombres.Trim();
        Apellidos = apellidos.Trim();
        Correo = correo.Trim();
        Telefono1 = telefono1.Trim();
        Telefono2 = telefono2?.Trim();
        Telefono3 = telefono3?.Trim();

        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza los datos del contacto
    /// </summary>
    public void Actualizar(
        string identificacion,
        string nombres,
        string apellidos,
        string correo,
        string telefono1,
        string? telefono2,
        string? telefono3,
        string usuarioAuditoria)
    {
        if (string.IsNullOrWhiteSpace(identificacion))
            throw new ArgumentException("La identificación es requerida", nameof(identificacion));
        if (string.IsNullOrWhiteSpace(nombres))
            throw new ArgumentException("Los nombres son requeridos", nameof(nombres));
        if (string.IsNullOrWhiteSpace(apellidos))
            throw new ArgumentException("Los apellidos son requeridos", nameof(apellidos));
        if (string.IsNullOrWhiteSpace(correo))
            throw new ArgumentException("El correo es requerido", nameof(correo));
        if (string.IsNullOrWhiteSpace(telefono1))
            throw new ArgumentException("El teléfono 1 es requerido", nameof(telefono1));

        Identificacion = identificacion.Trim();
        Nombres = nombres.Trim();
        Apellidos = apellidos.Trim();
        Correo = correo.Trim();
        Telefono1 = telefono1.Trim();
        Telefono2 = telefono2?.Trim();
        Telefono3 = telefono3?.Trim();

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
