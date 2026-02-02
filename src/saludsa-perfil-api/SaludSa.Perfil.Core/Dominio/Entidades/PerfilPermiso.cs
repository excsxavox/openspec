using SaludSa.Compartido.Dominio.Entidades;
using System.Diagnostics.CodeAnalysis;

namespace SaludSa.Perfil.Core.Dominio.Entidades;

/// <summary>
/// Relación entre Perfil y Permiso con flag de permitido/denegado
/// </summary>
public class PerfilPermiso : EntidadAuditable
{
    [SuppressMessage(
        "Major Code Smell",
        "S1144:Unused private types or members should be removed",
        Justification = "Identificador asignado por EF Core al materializar la entidad.")]
    public int IdPerfilPermiso { get; private set; }
    public Guid IdPerfil { get; private set; }
    public Guid IdPermiso { get; private set; }
    public bool Permitido { get; private set; }

    // Navegación
    public Perfil Perfil { get; private set; } = null!;
    // Permiso ahora está en otro microservicio (Menu), solo mantenemos el GUID

    // Constructor para EF Core
    private PerfilPermiso() { }

    /// <summary>
    /// Constructor de la relación Perfil-Permiso
    /// </summary>
    /// <param name="idPerfil">ID del perfil</param>
    /// <param name="idPermiso">ID del permiso</param>
    /// <param name="permitido">Indica si el permiso está permitido o denegado</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la creación</param>
    public PerfilPermiso(
        Guid idPerfil,
        Guid idPermiso,
        bool permitido,
        string usuarioAuditoria)
    {
        IdPerfil = idPerfil;
        IdPermiso = idPermiso;
        Permitido = permitido;

        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Cambia el estado del permiso (permitido/denegado)
    /// </summary>
    /// <param name="permitido">Nuevo estado del permiso</param>
    /// <param name="usuarioAuditoria">Usuario que realiza el cambio</param>
    public void CambiarPermiso(bool permitido, string usuarioAuditoria)
    {
        Permitido = permitido;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Marca la relación como eliminada (soft delete)
    /// </summary>
    /// <param name="usuarioAuditoria">Usuario que realiza la eliminación</param>
    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }

    /// <summary>
    /// Reactiva una relación previamente eliminada
    /// </summary>
    /// <param name="usuarioAuditoria">Usuario que realiza la reactivación</param>
    public void Reactivar(string usuarioAuditoria)
    {
        MarcarReactivacion(usuarioAuditoria);
    }
}

