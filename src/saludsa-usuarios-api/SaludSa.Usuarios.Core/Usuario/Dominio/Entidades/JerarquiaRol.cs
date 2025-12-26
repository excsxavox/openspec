using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

/// <summary>
/// Entidad JerarquiaRol - Define roles jerárquicos dentro de una compañía
/// </summary>
public class JerarquiaRol : EntidadAuditableConCompania
{
    /// <summary>
    /// Identificador único del rol
    /// </summary>
    public Guid IdRol { get; private set; }

    /// <summary>
    /// Identificador del rol padre (nullable - NULL si es raíz)
    /// </summary>
    public Guid? IdRolPadre { get; private set; }

    /// <summary>
    /// Código único del rol (Ej: SPONSOR, TPA, ADMINISTRADOR)
    /// </summary>
    public string CodigoRol { get; private set; }

    /// <summary>
    /// Nombre descriptivo del rol
    /// </summary>
    public string NombreRol { get; private set; }

    /// <summary>
    /// Ruta materializada /&lt;Prefijo&gt;/&lt;IdRaiz&gt;/.../&lt;IdRol&gt;
    /// </summary>
    public string RutaRol { get; private set; }

    /// <summary>
    /// Nivel jerárquico informativo
    /// </summary>
    public int Nivel { get; private set; }

    // Constructor privado para Entity Framework
    private JerarquiaRol()
    {
        CodigoRol = string.Empty;
        NombreRol = string.Empty;
        RutaRol = string.Empty;
    }

    /// <summary>
    /// Constructor para crear un nuevo rol jerárquico
    /// </summary>
    public JerarquiaRol(
        Guid idCompania,
        Guid? idRolPadre,
        string codigoRol,
        string nombreRol,
        string rutaRol,
        int nivel,
        string usuarioAuditoria)
    {
        if (idCompania == Guid.Empty)
            throw new ArgumentException("El IdCompania es requerido", nameof(idCompania));

        if (string.IsNullOrWhiteSpace(codigoRol))
            throw new ArgumentException("El código del rol es requerido", nameof(codigoRol));

        if (string.IsNullOrWhiteSpace(nombreRol))
            throw new ArgumentException("El nombre del rol es requerido", nameof(nombreRol));

        if (string.IsNullOrWhiteSpace(rutaRol))
            throw new ArgumentException("La ruta del rol es requerida", nameof(rutaRol));

        if (nivel < 0)
            throw new ArgumentException("El nivel debe ser mayor o igual a cero", nameof(nivel));

        IdRol = Guid.NewGuid();
        EstablecerCompania(idCompania);
        IdRolPadre = idRolPadre;
        CodigoRol = codigoRol;
        NombreRol = nombreRol;
        RutaRol = rutaRol;
        Nivel = nivel;
        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza la información del rol
    /// </summary>
    public void Actualizar(
        string nombreRol,
        string rutaRol,
        int nivel,
        string usuarioAuditoria)
    {
        if (string.IsNullOrWhiteSpace(nombreRol))
            throw new ArgumentException("El nombre del rol es requerido", nameof(nombreRol));

        if (string.IsNullOrWhiteSpace(rutaRol))
            throw new ArgumentException("La ruta del rol es requerida", nameof(rutaRol));

        if (nivel < 0)
            throw new ArgumentException("El nivel debe ser mayor o igual a cero", nameof(nivel));

        NombreRol = nombreRol;
        RutaRol = rutaRol;
        Nivel = nivel;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Desactiva el rol
    /// </summary>
    public void Desactivar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }

    /// <summary>
    /// Activa el rol
    /// </summary>
    public void Activar(string usuarioAuditoria)
    {
        MarcarReactivacion(usuarioAuditoria);
    }
}

