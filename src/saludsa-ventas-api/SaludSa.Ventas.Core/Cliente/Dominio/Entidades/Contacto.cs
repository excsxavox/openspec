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
    public string Telefonos { get; private set; } = string.Empty; // Mantener por compatibilidad
    public string? Telefono2 { get; private set; }
    public string? Telefono3 { get; private set; }

    // Navegación
    public Cliente Cliente { get; private set; } = null!;

    // Constructor privado para Entity Framework
    private Contacto() { }

    /// <summary>
    /// Constructor para crear un nuevo contacto usando configuración
    /// </summary>
    public Contacto(
        Guid idClientes,
        ContactoConfiguracion configuracion,
        string usuarioAuditoria)
    {
        if (idClientes == Guid.Empty)
            throw new ArgumentException("El IdClientes no puede ser vacío", nameof(idClientes));
        if (configuracion == null)
            throw new ArgumentNullException(nameof(configuracion));

        ValidarConfiguracionContacto(configuracion);

        IdContactos = Guid.NewGuid();
        IdClientes = idClientes;
        IdCatTipoContacto = configuracion.IdCatTipoContacto;
        Identificacion = configuracion.Identificacion.Trim();
        Nombres = configuracion.Nombres.Trim();
        Apellidos = configuracion.Apellidos.Trim();
        Correo = configuracion.Correo.Trim();
        Telefonos = configuracion.Telefonos.Trim();
        Telefono2 = configuracion.Telefono2?.Trim();
        Telefono3 = configuracion.Telefono3?.Trim();

        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Constructor para crear un nuevo contacto (mantener compatibilidad)
    /// </summary>
    [Obsolete("Use el constructor que acepta ContactoConfiguracion en su lugar. Este constructor será removido en una versión futura.")]
    public Contacto(
        Guid idClientes,
        string idCatTipoContacto,
        string identificacion,
        string nombres,
        string apellidos,
        string correo,
        string telefonos,
        string usuarioAuditoria,
        string? telefono2 = null,
        string? telefono3 = null)
    {
        var configuracion = new ContactoConfiguracion
        {
            IdCatTipoContacto = idCatTipoContacto,
            Identificacion = identificacion,
            Nombres = nombres,
            Apellidos = apellidos,
            Correo = correo,
            Telefonos = telefonos,
            Telefono2 = telefono2,
            Telefono3 = telefono3
        };

        if (idClientes == Guid.Empty)
            throw new ArgumentException("El IdClientes no puede ser vacío", nameof(idClientes));

        ValidarConfiguracionContacto(configuracion);

        IdContactos = Guid.NewGuid();
        IdClientes = idClientes;
        IdCatTipoContacto = configuracion.IdCatTipoContacto;
        Identificacion = configuracion.Identificacion.Trim();
        Nombres = configuracion.Nombres.Trim();
        Apellidos = configuracion.Apellidos.Trim();
        Correo = configuracion.Correo.Trim();
        Telefonos = configuracion.Telefonos.Trim();
        Telefono2 = configuracion.Telefono2?.Trim();
        Telefono3 = configuracion.Telefono3?.Trim();

        MarcarCreacion(usuarioAuditoria);
    }

    private static void ValidarConfiguracionContacto(ContactoConfiguracion configuracion)
    {
        if (string.IsNullOrWhiteSpace(configuracion.IdCatTipoContacto))
            throw new ArgumentException("El IdCatTipoContacto es requerido", nameof(configuracion));
        if (string.IsNullOrWhiteSpace(configuracion.Identificacion))
            throw new ArgumentException("La identificación es requerida", nameof(configuracion));
        if (string.IsNullOrWhiteSpace(configuracion.Nombres))
            throw new ArgumentException("Los nombres son requeridos", nameof(configuracion));
        if (string.IsNullOrWhiteSpace(configuracion.Apellidos))
            throw new ArgumentException("Los apellidos son requeridos", nameof(configuracion));
        if (string.IsNullOrWhiteSpace(configuracion.Correo))
            throw new ArgumentException("El correo es requerido", nameof(configuracion));
        if (string.IsNullOrWhiteSpace(configuracion.Telefonos))
            throw new ArgumentException("El teléfono es requerido", nameof(configuracion));
    }

    /// <summary>
    /// Actualiza los datos del contacto usando configuración
    /// </summary>
    public void Actualizar(ContactoConfiguracion configuracion, string usuarioAuditoria)
    {
        if (configuracion == null)
            throw new ArgumentNullException(nameof(configuracion));

        ValidarConfiguracionContacto(configuracion);

        IdCatTipoContacto = configuracion.IdCatTipoContacto;
        Identificacion = configuracion.Identificacion.Trim();
        Nombres = configuracion.Nombres.Trim();
        Apellidos = configuracion.Apellidos.Trim();
        Correo = configuracion.Correo.Trim();
        Telefonos = configuracion.Telefonos.Trim();
        Telefono2 = configuracion.Telefono2?.Trim();
        Telefono3 = configuracion.Telefono3?.Trim();

        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza los datos del contacto (mantener compatibilidad)
    /// </summary>
    [Obsolete("Use el método Actualizar que acepta ContactoConfiguracion en su lugar. Este método será removido en una versión futura.")]
    public void Actualizar(
        DatosActualizacionContacto datos,
        string usuarioAuditoria)
    {
        if (datos == null)
            throw new ArgumentNullException(nameof(datos));

        var configuracion = new ContactoConfiguracion
        {
            IdCatTipoContacto = datos.IdCatTipoContacto,
            Identificacion = datos.Identificacion,
            Nombres = datos.Nombres,
            Apellidos = datos.Apellidos,
            Correo = datos.Correo,
            Telefonos = datos.Telefonos,
            Telefono2 = datos.Telefono2,
            Telefono3 = datos.Telefono3
        };

        Actualizar(configuracion, usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza los datos del contacto (sobrecarga para compatibilidad con código existente)
    /// </summary>
    [Obsolete("Use el método Actualizar que acepta ContactoConfiguracion en su lugar. Este método será removido en una versión futura.")]
    public void Actualizar(
        string idCatTipoContacto,
        string identificacion,
        string nombres,
        string apellidos,
        string correo,
        string telefonos,
        string usuarioAuditoria,
        string? telefono2 = null,
        string? telefono3 = null)
    {
        var configuracion = new ContactoConfiguracion
        {
            IdCatTipoContacto = idCatTipoContacto,
            Identificacion = identificacion,
            Nombres = nombres,
            Apellidos = apellidos,
            Correo = correo,
            Telefonos = telefonos,
            Telefono2 = telefono2,
            Telefono3 = telefono3
        };

        Actualizar(configuracion, usuarioAuditoria);
    }

    /// <summary>
    /// Realiza soft delete del contacto
    /// </summary>
    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }

    /// <summary>
    /// Configuración para crear/actualizar un contacto
    /// Agrupa los parámetros relacionados para reducir la complejidad del constructor
    /// </summary>
    public class ContactoConfiguracion
    {
        public string IdCatTipoContacto { get; set; } = string.Empty;
        public string Identificacion { get; set; } = string.Empty;
        public string Nombres { get; set; } = string.Empty;
        public string Apellidos { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public string Telefonos { get; set; } = string.Empty;
        public string? Telefono2 { get; set; }
        public string? Telefono3 { get; set; }
    }

    /// <summary>
    /// Datos para actualizar un contacto (agrupa parámetros para reducir complejidad)
    /// </summary>
    public sealed class DatosActualizacionContacto
    {
        public string IdCatTipoContacto { get; set; } = string.Empty;
        public string Identificacion { get; set; } = string.Empty;
        public string Nombres { get; set; } = string.Empty;
        public string Apellidos { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public string Telefonos { get; set; } = string.Empty;
        public string? Telefono2 { get; set; }
        public string? Telefono3 { get; set; }
    }
}
