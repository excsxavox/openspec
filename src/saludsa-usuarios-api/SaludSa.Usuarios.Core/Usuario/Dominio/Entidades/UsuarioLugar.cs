using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

/// <summary>
/// Entidad UsuarioLugar - Relación entre Usuario y Lugar
/// </summary>
public class UsuarioLugar : EntidadAuditable
{
    /// <summary>
    /// Identificador único de la relación usuario-lugar
    /// </summary>
    public Guid IdUsuarioLugar { get; private set; }

    /// <summary>
    /// Identificador del usuario
    /// </summary>
    public Guid IdUsuario { get; private set; }

    /// <summary>
    /// Identificador del lugar
    /// </summary>
    public Guid IdLugar { get; private set; }

    // Constructor privado para Entity Framework
    private UsuarioLugar()
    {
    }

    /// <summary>
    /// Constructor para crear una nueva relación usuario-lugar
    /// </summary>
    public UsuarioLugar(
        Guid idUsuario,
        Guid idLugar,
        string usuarioAuditoria)
    {
        if (idUsuario == Guid.Empty)
            throw new ArgumentException("El IdUsuario es requerido", nameof(idUsuario));

        if (idLugar == Guid.Empty)
            throw new ArgumentException("El IdLugar es requerido", nameof(idLugar));

        IdUsuarioLugar = Guid.NewGuid();
        IdUsuario = idUsuario;
        IdLugar = idLugar;
        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Desactiva la relación usuario-lugar
    /// </summary>
    public new void Desactivar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }

    /// <summary>
    /// Activa la relación usuario-lugar
    /// </summary>
    public void Activar(string usuarioAuditoria)
    {
        MarcarReactivacion(usuarioAuditoria);
    }
}

