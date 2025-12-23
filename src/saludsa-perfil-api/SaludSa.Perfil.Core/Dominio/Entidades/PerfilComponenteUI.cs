using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Perfil.Core.Dominio.Entidades;

/// <summary>
/// Relación entre Perfil y ComponenteUI con acciones permitidas
/// </summary>
public class PerfilComponenteUI : EntidadAuditable
{
    public Guid IdPerfilComponente { get; private set; }
    public Guid IdPerfil { get; private set; }
    public Guid IdComponenteUI { get; private set; }
    public string? AccionesPermitidas { get; private set; }

    // Navegación
    public Perfil Perfil { get; private set; } = null!;

    // Constructor para EF Core
    private PerfilComponenteUI() { }

    public PerfilComponenteUI(
        Guid idPerfil,
        Guid idComponenteUI,
        string? accionesPermitidas,
        string usuarioAuditoria)
    {
        IdPerfilComponente = Guid.NewGuid();
        IdPerfil = idPerfil;
        IdComponenteUI = idComponenteUI;
        AccionesPermitidas = accionesPermitidas;

        MarcarCreacion(usuarioAuditoria);
    }

    public void ActualizarAcciones(string? accionesPermitidas, string usuarioAuditoria)
    {
        AccionesPermitidas = accionesPermitidas;
        MarcarModificacion(usuarioAuditoria);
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

