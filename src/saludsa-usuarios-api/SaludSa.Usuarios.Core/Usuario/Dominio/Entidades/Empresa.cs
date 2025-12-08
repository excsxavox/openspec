namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

/// <summary>
/// Entidad Empresa
/// </summary>
public class Empresa
{
    /// <summary>
    /// Identificador único de la empresa
    /// </summary>
    public Guid IdEmpresa { get; private set; }

    /// <summary>
    /// Nombre o razón social de la empresa
    /// </summary>
    public string Nombre { get; private set; }

    /// <summary>
    /// NIT o identificación tributaria
    /// </summary>
    public string Nit { get; private set; }

    /// <summary>
    /// Indica si la empresa está activa
    /// </summary>
    public bool EsActiva { get; private set; }

    /// <summary>
    /// Fecha de creación del registro
    /// </summary>
    public DateTime FechaCreacion { get; private set; }

    /// <summary>
    /// Fecha de última modificación
    /// </summary>
    public DateTime FechaModificacion { get; private set; }

    /// <summary>
    /// Correo de contacto de la empresa
    /// </summary>
    public string? CorreoContacto { get; private set; }

    /// <summary>
    /// Teléfono de contacto
    /// </summary>
    public string? Telefono { get; private set; }

    /// <summary>
    /// Dirección de la empresa
    /// </summary>
    public string? Direccion { get; private set; }

    // Constructor privado para Entity Framework
    private Empresa()
    {
        Nombre = string.Empty;
        Nit = string.Empty;
    }

    /// <summary>
    /// Constructor para crear una nueva empresa
    /// </summary>
    public Empresa(
        string nombre,
        string nit,
        string? correoContacto = null,
        string? telefono = null,
        string? direccion = null)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ArgumentException("El nombre de la empresa es requerido", nameof(nombre));

        if (string.IsNullOrWhiteSpace(nit))
            throw new ArgumentException("El NIT de la empresa es requerido", nameof(nit));

        IdEmpresa = Guid.NewGuid();
        Nombre = nombre;
        Nit = nit;
        CorreoContacto = correoContacto;
        Telefono = telefono;
        Direccion = direccion;
        EsActiva = true;
        FechaCreacion = DateTime.UtcNow;
        FechaModificacion = DateTime.UtcNow;
    }

    /// <summary>
    /// Actualiza la información de la empresa
    /// </summary>
    public void Actualizar(
        string nombre,
        string? correoContacto = null,
        string? telefono = null,
        string? direccion = null)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ArgumentException("El nombre de la empresa es requerido", nameof(nombre));

        Nombre = nombre;
        CorreoContacto = correoContacto;
        Telefono = telefono;
        Direccion = direccion;
        FechaModificacion = DateTime.UtcNow;
    }

    /// <summary>
    /// Desactiva la empresa
    /// </summary>
    public void Desactivar()
    {
        EsActiva = false;
        FechaModificacion = DateTime.UtcNow;
    }

    /// <summary>
    /// Activa la empresa
    /// </summary>
    public void Activar()
    {
        EsActiva = true;
        FechaModificacion = DateTime.UtcNow;
    }
}
