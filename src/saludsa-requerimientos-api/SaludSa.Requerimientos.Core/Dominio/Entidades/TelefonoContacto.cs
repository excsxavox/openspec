using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Requerimientos.Core.Dominio.Entidades;

/// <summary>
/// Representa un teléfono de contacto asociado a una solicitud
/// </summary>
public class TelefonoContacto : EntidadAuditable
{
    public Guid IdTelefonosContacto { get; private set; }
    public Guid IdSolicitudes { get; private set; }
    public string IdCatTipoContacto { get; private set; } = string.Empty;
    public string IdCatCodigoPais { get; private set; } = string.Empty;
    public string NumeroTelefono { get; private set; } = string.Empty;
    public bool EsPrincipal { get; private set; }

    // Navegación
    public Solicitud Solicitud { get; private set; } = null!;

    // Constructor para EF Core
    private TelefonoContacto() { }

    public TelefonoContacto(
        Guid idSolicitudes,
        string idCatTipoContacto,
        string idCatCodigoPais,
        string numeroTelefono,
        bool esPrincipal,
        string usuarioAuditoria)
    {
        IdTelefonosContacto = Guid.NewGuid();
        IdSolicitudes = idSolicitudes;
        IdCatTipoContacto = idCatTipoContacto;
        IdCatCodigoPais = idCatCodigoPais;
        NumeroTelefono = numeroTelefono;
        EsPrincipal = esPrincipal;

        MarcarCreacion(usuarioAuditoria);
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
