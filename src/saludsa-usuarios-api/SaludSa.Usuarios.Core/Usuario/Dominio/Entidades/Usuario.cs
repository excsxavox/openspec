namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

/// <summary>
/// Entidad Usuario en el dominio
/// </summary>
public class Usuario
{
    /// <summary>
    /// Identificador único del usuario
    /// </summary>
    public Guid IdUsuario { get; private set; }

    /// <summary>
    /// Correo electrónico (encriptado)
    /// </summary>
    public string Correo { get; private set; }

    /// <summary>
    /// Hash SHA-256 del correo (para búsquedas)
    /// </summary>
    public string HashCorreo { get; private set; }

    /// <summary>
    /// Nombre del usuario
    /// </summary>
    public string Nombre { get; private set; }

    /// <summary>
    /// Apellido del usuario
    /// </summary>
    public string Apellido { get; private set; }

    /// <summary>
    /// Tipo de usuario (Interno/Externo)
    /// </summary>
    public TipoUsuario Tipo { get; private set; }

    /// <summary>
    /// Identificador de la empresa a la que pertenece
    /// </summary>
    public Guid IdEmpresa { get; private set; }

    /// <summary>
    /// Indica si el usuario está activo
    /// </summary>
    public bool EsActivo { get; private set; }

    /// <summary>
    /// Fecha de creación del usuario
    /// </summary>
    public DateTime FechaCreacion { get; private set; }

    /// <summary>
    /// Fecha de última modificación
    /// </summary>
    public DateTime FechaModificacion { get; private set; }

    /// <summary>
    /// Nombre completo del usuario
    /// </summary>
    public string NombreCompleto => $"{Nombre} {Apellido}";

    // Constructor privado para Entity Framework
    private Usuario()
    {
        Correo = string.Empty;
        HashCorreo = string.Empty;
        Nombre = string.Empty;
        Apellido = string.Empty;
    }

    /// <summary>
    /// Constructor para crear un nuevo usuario
    /// </summary>
    public Usuario(
        string correo,
        string hashCorreo,
        string nombre,
        string apellido,
        TipoUsuario tipo,
        Guid idEmpresa)
    {
        if (string.IsNullOrWhiteSpace(correo))
            throw new ArgumentException("El correo es requerido", nameof(correo));

        if (string.IsNullOrWhiteSpace(hashCorreo))
            throw new ArgumentException("El hash del correo es requerido", nameof(hashCorreo));

        if (string.IsNullOrWhiteSpace(nombre))
            throw new ArgumentException("El nombre es requerido", nameof(nombre));

        if (string.IsNullOrWhiteSpace(apellido))
            throw new ArgumentException("El apellido es requerido", nameof(apellido));

        if (idEmpresa == Guid.Empty)
            throw new ArgumentException("El ID de empresa es requerido", nameof(idEmpresa));

        IdUsuario = Guid.NewGuid();
        Correo = correo;
        HashCorreo = hashCorreo;
        Nombre = nombre;
        Apellido = apellido;
        Tipo = tipo;
        IdEmpresa = idEmpresa;
        EsActivo = true;
        FechaCreacion = DateTime.UtcNow;
        FechaModificacion = DateTime.UtcNow;
    }

    /// <summary>
    /// Actualiza los datos del usuario
    /// </summary>
    public void Actualizar(string nombre, string apellido, Guid idEmpresa)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ArgumentException("El nombre es requerido", nameof(nombre));

        if (string.IsNullOrWhiteSpace(apellido))
            throw new ArgumentException("El apellido es requerido", nameof(apellido));

        Nombre = nombre;
        Apellido = apellido;
        IdEmpresa = idEmpresa;
        FechaModificacion = DateTime.UtcNow;
    }

    /// <summary>
    /// Actualiza el correo y su hash
    /// </summary>
    public void ActualizarCorreo(string correo, string hashCorreo)
    {
        if (string.IsNullOrWhiteSpace(correo))
            throw new ArgumentException("El correo es requerido", nameof(correo));

        if (string.IsNullOrWhiteSpace(hashCorreo))
            throw new ArgumentException("El hash del correo es requerido", nameof(hashCorreo));

        Correo = correo;
        HashCorreo = hashCorreo;
        FechaModificacion = DateTime.UtcNow;
    }

    /// <summary>
    /// Desactiva el usuario
    /// </summary>
    public void Desactivar()
    {
        EsActivo = false;
        FechaModificacion = DateTime.UtcNow;
    }

    /// <summary>
    /// Activa el usuario
    /// </summary>
    public void Activar()
    {
        EsActivo = true;
        FechaModificacion = DateTime.UtcNow;
    }

    /// <summary>
    /// Cambia el tipo de usuario
    /// </summary>
    public void CambiarTipo(TipoUsuario nuevoTipo)
    {
        Tipo = nuevoTipo;
        FechaModificacion = DateTime.UtcNow;
    }
}

