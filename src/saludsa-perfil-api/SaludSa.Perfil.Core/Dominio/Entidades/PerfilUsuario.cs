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

    public void ActualizarVigencia(
        DateTime vigenteDesde,
        DateTime? vigenteHasta,
        string usuarioAuditoria)
    {
        VigenteDesde = vigenteDesde;
        VigenteHasta = vigenteHasta;
        MarcarModificacion(usuarioAuditoria);
    }

    public bool EstaVigente(DateTime fecha)
    {
        return fecha >= VigenteDesde && 
               (!VigenteHasta.HasValue || fecha <= VigenteHasta.Value);
    }

    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }

    public void Reactivar(string usuarioAuditoria)
    {
        MarcarReactivacion(usuarioAuditoria);
    }
}

