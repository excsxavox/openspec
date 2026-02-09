using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

/// <summary>
/// Entidad Compania
/// </summary>
public class Compania : EntidadAuditable
{
    /// <summary>
    /// Identificador único de la compañía
    /// </summary>
    public Guid IdCompania { get; private set; }

    /// <summary>
    /// Código de la compañía (Ej: ANDINA, BANCO_INT)
    /// </summary>
    public string? CodigoCompania { get; private set; }

    /// <summary>
    /// Razón social de la compañía
    /// </summary>
    public string RazonSocial { get; private set; }

    /// <summary>
    /// Tipo de compañía (INTERNO/EXTERNO)
    /// </summary>
    public TipoUsuario TipoCompania { get; private set; }

    /// <summary>
    /// URL del blob donde se almacena el logo de la compañía. Se usa esta URL para obtener la imagen (opcional).
    /// </summary>
    public string? LogoUrl { get; private set; }

    // Constructor privado para Entity Framework
    private Compania()
    {
        CodigoCompania = null;
        RazonSocial = string.Empty;
    }

    /// <summary>
    /// Constructor para crear una nueva compañía
    /// </summary>
    public Compania(
        string? codigoCompania,
        string razonSocial,
        TipoUsuario tipoCompania,
        string usuarioAuditoria)
    {
        if (string.IsNullOrWhiteSpace(razonSocial))
            throw new ArgumentException("La razón social de la compañía es requerida", nameof(razonSocial));

        IdCompania = Guid.NewGuid();
        CodigoCompania = codigoCompania;
        RazonSocial = razonSocial;
        TipoCompania = tipoCompania;
        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza la información de la compañía
    /// </summary>
    public void Actualizar(
        string razonSocial,
        TipoUsuario tipoCompania,
        string usuarioAuditoria)
    {
        if (string.IsNullOrWhiteSpace(razonSocial))
            throw new ArgumentException("La razón social de la compañía es requerida", nameof(razonSocial));

        RazonSocial = razonSocial;
        TipoCompania = tipoCompania;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza solo el tipo de compañía
    /// </summary>
    public void CambiarTipoCompania(TipoUsuario tipoCompania, string usuarioAuditoria)
    {
        TipoCompania = tipoCompania;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Desactiva la compañía
    /// </summary>
    public void Desactivar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }

    /// <summary>
    /// Activa la compañía
    /// </summary>
    public void Activar(string usuarioAuditoria)
    {
        MarcarReactivacion(usuarioAuditoria);
    }
}

