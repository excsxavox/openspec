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

    /// <summary>
    /// Constructor de la entidad TelefonoContacto
    /// </summary>
    /// <param name="idSolicitudes">ID de la solicitud a la que pertenece</param>
    /// <param name="idCatTipoContacto">ID del catálogo de tipo de contacto</param>
    /// <param name="idCatCodigoPais">ID del catálogo de código de país</param>
    /// <param name="numeroTelefono">Número de teléfono</param>
    /// <param name="esPrincipal">Indica si es el teléfono principal</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la creación</param>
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

    /// <summary>
    /// Marca el teléfono como eliminado (soft delete)
    /// </summary>
    /// <param name="usuarioAuditoria">Usuario que realiza la eliminación</param>
    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }

    /// <summary>
    /// Reactiva un teléfono previamente eliminado
    /// </summary>
    /// <param name="usuarioAuditoria">Usuario que realiza la reactivación</param>
    public void Reactivar(string usuarioAuditoria)
    {
        MarcarReactivacion(usuarioAuditoria);
    }
}
