using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

/// <summary>
/// Entidad Usuario en el dominio
/// </summary>
public class Usuario : EntidadAuditableConCompania
{
    private const string UsuarioSistema = "sistema";
    
    /// <summary>
    /// Identificador único del usuario
    /// </summary>
    public Guid IdUsuario { get; private set; }

    /// <summary>
    /// Correo electrónico (encriptado)
    /// </summary>
    public string Correo { get; private set; }

    /// <summary>
    /// Documento de identificación
    /// </summary>
    public string Documento { get; private set; }

    /// <summary>
    /// Tipo de identificación
    /// </summary>
    public Guid? TipoIdentificacion { get; private set; }

    /// <summary>
    /// Código de identificación (CEDULA, PASAPORTE, etc.)
    /// </summary>
    public string? CodigoIdentificacion { get; private set; }

    /// <summary>
    /// Nombre de usuario (login)
    /// </summary>
    public string NombreUsuario { get; private set; }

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
    /// Identificador de Affinity (nullable)
    /// </summary>
    public int? IdAffinity { get; private set; }

    /// <summary>
    /// Nombre completo del usuario
    /// </summary>
    public string NombreCompleto => $"{Nombre} {Apellido}";

    // Constructor privado para Entity Framework
    private Usuario()
    {
        Correo = string.Empty;
        Nombre = string.Empty;
        Apellido = string.Empty;
        Documento = string.Empty;
        NombreUsuario = string.Empty;
    }

    /// <summary>
    /// Constructor principal alineado al modelo de datos (incluye auditoría).
    /// </summary>
    public Usuario(DatosUsuario datos)
    {
        ArgumentNullException.ThrowIfNull(datos);

        if (string.IsNullOrWhiteSpace(datos.Correo))
            throw new ArgumentException("El correo es requerido");

        if (string.IsNullOrWhiteSpace(datos.Nombre))
            throw new ArgumentException("El nombre es requerido");

        if (string.IsNullOrWhiteSpace(datos.Apellido))
            throw new ArgumentException("El apellido es requerido");

        if (datos.IdCompania == Guid.Empty)
            throw new ArgumentException("El ID de compañía es requerido");

        if (string.IsNullOrWhiteSpace(datos.NombreUsuario))
            throw new ArgumentException("El nombre de usuario es requerido");

        IdUsuario = Guid.NewGuid();
        Correo = datos.Correo;
        Nombre = datos.Nombre;
        Apellido = datos.Apellido;
        Tipo = datos.Tipo;
        EstablecerCompania(datos.IdCompania);
        Documento = datos.Documento ?? string.Empty;
        TipoIdentificacion = null;
        CodigoIdentificacion = null;
        NombreUsuario = datos.NombreUsuario;

        MarcarCreacion(datos.UsuarioAuditoria);
    }

    /// <summary>
    /// Constructor de compatibilidad (usa valores por defecto para campos nuevos).
    /// </summary>
    public Usuario(
        string correo,
        string nombre,
        string apellido,
        TipoUsuario tipo,
        Guid idCompania)
        : this(new DatosUsuario(
            correo,
            nombre,
            apellido,
            tipo,
            idCompania,
            Documento: string.Empty,
            NombreUsuario: correo,
            UsuarioAuditoria: UsuarioSistema))
    {
    }

    /// <summary>
    /// Actualiza los datos del usuario
    /// </summary>
    public void Actualizar(string nombre, string apellido, Guid idCompania, string usuarioAuditoria = UsuarioSistema)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ArgumentException("El nombre es requerido", nameof(nombre));

        if (string.IsNullOrWhiteSpace(apellido))
            throw new ArgumentException("El apellido es requerido", nameof(apellido));

        Nombre = nombre;
        Apellido = apellido;
        EstablecerCompania(idCompania);
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza el correo
    /// </summary>
    public void ActualizarCorreo(string correo, string usuarioAuditoria = UsuarioSistema)
    {
        if (string.IsNullOrWhiteSpace(correo))
            throw new ArgumentException("El correo es requerido", nameof(correo));

        Correo = correo;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza el nombre de usuario
    /// </summary>
    public void ActualizarNombreUsuario(string nombreUsuario, string usuarioAuditoria = UsuarioSistema)
    {
        if (nombreUsuario == null)
            throw new ArgumentException("El nombre de usuario no puede ser null", nameof(nombreUsuario));

        NombreUsuario = nombreUsuario;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Desactiva el usuario
    /// </summary>
    public void Desactivar(string usuarioAuditoria = UsuarioSistema)
    {
        MarcarEliminacion(usuarioAuditoria);
    }

    /// <summary>
    /// Activa el usuario
    /// </summary>
    public void Activar(string usuarioAuditoria = UsuarioSistema)
    {
        MarcarReactivacion(usuarioAuditoria);
    }

    /// <summary>
    /// Cambia el tipo de usuario
    /// </summary>
    public void CambiarTipo(TipoUsuario nuevoTipo, string usuarioAuditoria = UsuarioSistema)
    {
        Tipo = nuevoTipo;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Establece el tipo de identificación
    /// </summary>
    public void EstablecerTipoIdentificacion(Guid? tipoIdentificacion, string usuarioAuditoria = UsuarioSistema)
    {
        TipoIdentificacion = tipoIdentificacion;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Establece el código de identificación
    /// </summary>
    public void EstablecerCodigoIdentificacion(string? codigoIdentificacion, string usuarioAuditoria = UsuarioSistema)
    {
        CodigoIdentificacion = codigoIdentificacion;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Establece el tipo y código de identificación
    /// </summary>
    public void EstablecerIdentificacion(Guid? tipoIdentificacion, string? codigoIdentificacion, string usuarioAuditoria = UsuarioSistema)
    {
        TipoIdentificacion = tipoIdentificacion;
        CodigoIdentificacion = codigoIdentificacion;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza el documento de identificación
    /// </summary>
    public void ActualizarDocumento(string documento, string usuarioAuditoria = UsuarioSistema)
    {
        Documento = documento ?? string.Empty;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Establece el IdAffinity del usuario
    /// </summary>
    public void EstablecerIdAffinity(int? idAffinity, string usuarioAuditoria = UsuarioSistema)
    {
        IdAffinity = idAffinity;
        MarcarModificacion(usuarioAuditoria);
    }
}

public sealed record DatosUsuario(
    string Correo,
    string Nombre,
    string Apellido,
    TipoUsuario Tipo,
    Guid IdCompania,
    string Documento,
    string NombreUsuario,
    string UsuarioAuditoria);

public static class FabricaUsuario
{
    public static Usuario Crear(DatosUsuario datos)
    {
        ArgumentNullException.ThrowIfNull(datos);
        return new Usuario(datos);
    }
}

