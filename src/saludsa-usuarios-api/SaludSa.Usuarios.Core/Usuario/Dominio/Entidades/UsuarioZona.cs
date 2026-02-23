using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

/// <summary>
/// Entidad UsuarioZona - Relación entre Usuario y Zona
/// </summary>
public class UsuarioZona : EntidadAuditable
{
    /// <summary>
    /// Identificador único de la relación usuario-zona
    /// </summary>
    public Guid IdUsuarioZona { get; private set; }

    /// <summary>
    /// Identificador del usuario
    /// </summary>
    public Guid IdUsuario { get; private set; }

    /// <summary>
    /// Identificador de la zona
    /// </summary>
    public Guid IdZona { get; private set; }

    // Constructor privado para Entity Framework
    private UsuarioZona()
    {
    }

    /// <summary>
    /// Constructor para crear una nueva relación usuario-zona
    /// </summary>
    public UsuarioZona(
        Guid idUsuario,
        Guid idZona,
        string usuarioAuditoria)
    {
        if (idUsuario == Guid.Empty)
            throw new ArgumentException("El IdUsuario es requerido", nameof(idUsuario));

        if (idZona == Guid.Empty)
            throw new ArgumentException("El IdZona es requerido", nameof(idZona));

        IdUsuarioZona = Guid.NewGuid();
        IdUsuario = idUsuario;
        IdZona = idZona;
        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Desactiva la relación usuario-zona
    /// </summary>
    public new void Desactivar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }

    /// <summary>
    /// Activa la relación usuario-zona
    /// </summary>
    public void Activar(string usuarioAuditoria)
    {
        MarcarReactivacion(usuarioAuditoria);
    }
}

