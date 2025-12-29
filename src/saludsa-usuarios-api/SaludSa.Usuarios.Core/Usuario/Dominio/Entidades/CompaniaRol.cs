using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

/// <summary>
/// Entidad CompaniaRol - Relación entre Compañía y Rol
/// </summary>
public class CompaniaRol : EntidadAuditableConCompania
{
    /// <summary>
    /// Identificador único de la relación compañía-rol
    /// </summary>
    public int IdCompaniaRol { get; private set; }

    /// <summary>
    /// Identificador del rol (relación con JerarquiaRol)
    /// </summary>
    public Guid IdRol { get; private set; }

    // Constructor privado para Entity Framework
    private CompaniaRol()
    {
    }

    /// <summary>
    /// Constructor para crear una nueva relación compañía-rol
    /// </summary>
    public CompaniaRol(
        Guid idCompania,
        Guid idRol,
        string usuarioAuditoria)
    {
        if (idRol == Guid.Empty)
            throw new ArgumentException("El IdRol es requerido", nameof(idRol));

        EstablecerCompania(idCompania);
        IdRol = idRol;
        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Desactiva la relación compañía-rol
    /// </summary>
    public void Desactivar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }

    /// <summary>
    /// Activa la relación compañía-rol
    /// </summary>
    public void Activar(string usuarioAuditoria)
    {
        MarcarReactivacion(usuarioAuditoria);
    }
}

