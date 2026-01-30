using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Perfil.Core.Dominio.Entidades;

/// <summary>
/// Representa la asignación de un perfil a un usuario
/// </summary>
public class PerfilUsuario : EntidadAuditable
{
    public Guid IdUsuarioPerfil { get; private set; }
    public Guid IdUsuario { get; private set; }
    public Guid IdPerfil { get; private set; }
    public Guid IdCompania { get; private set; }
    public DateTime FechaAsignacion { get; private set; }
    public DateTime VigenteDesde { get; private set; }
    public DateTime? VigenteHasta { get; private set; }

    // Navegación
    public Perfil Perfil { get; private set; } = null!;

    // Constructor para EF Core
    private PerfilUsuario() { }

    /// <summary>
    /// Constructor de la asignación de perfil a usuario
    /// </summary>
    /// <param name="idUsuario">ID del usuario</param>
    /// <param name="idPerfil">ID del perfil a asignar</param>
    /// <param name="idCompania">ID de la compañía</param>
    /// <param name="vigenteDesde">Fecha desde la cual el perfil es vigente</param>
    /// <param name="vigenteHasta">Fecha hasta la cual el perfil es vigente (opcional)</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la asignación</param>
    public PerfilUsuario(
        Guid idUsuario,
        Guid idPerfil,
        Guid idCompania,
        DateTime vigenteDesde,
        DateTime? vigenteHasta,
        string usuarioAuditoria)
    {
        IdUsuarioPerfil = Guid.NewGuid();
        IdUsuario = idUsuario;
        IdPerfil = idPerfil;
        IdCompania = idCompania;
        FechaAsignacion = DateTime.UtcNow;
        VigenteDesde = vigenteDesde;
        VigenteHasta = vigenteHasta;

        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza las fechas de vigencia del perfil asignado
    /// </summary>
    /// <param name="vigenteDesde">Nueva fecha de inicio de vigencia</param>
    /// <param name="vigenteHasta">Nueva fecha de fin de vigencia (opcional)</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la actualización</param>
    public void ActualizarVigencia(
        DateTime vigenteDesde,
        DateTime? vigenteHasta,
        string usuarioAuditoria)
    {
        VigenteDesde = vigenteDesde;
        VigenteHasta = vigenteHasta;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Verifica si el perfil está vigente en una fecha específica
    /// </summary>
    /// <param name="fecha">Fecha a verificar</param>
    /// <returns>True si el perfil está vigente en la fecha especificada</returns>
    public bool EstaVigente(DateTime fecha)
    {
        return fecha >= VigenteDesde && 
               (!VigenteHasta.HasValue || fecha <= VigenteHasta.Value);
    }

    /// <summary>
    /// Marca la asignación como eliminada (soft delete)
    /// </summary>
    /// <param name="usuarioAuditoria">Usuario que realiza la eliminación</param>
    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }

    /// <summary>
    /// Reactiva una asignación previamente eliminada
    /// </summary>
    /// <param name="usuarioAuditoria">Usuario que realiza la reactivación</param>
    public void Reactivar(string usuarioAuditoria)
    {
        MarcarReactivacion(usuarioAuditoria);
    }
}

