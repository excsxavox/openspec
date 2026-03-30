using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

/// <summary>
/// Entidad CompaniaNegocio - Relación de negocio entre compañías con roles
/// Representa un tenant que relaciona una compañía principal con una compañía relacionada y un rol específico
/// </summary>
public class CompaniaNegocio : EntidadAuditable
{
    /// <summary>
    /// Identificador único de la relación de negocio (tenant)
    /// </summary>
    public Guid IdTenant { get; private set; }

    /// <summary>
    /// Identificador de la compañía principal
    /// </summary>
    public Guid IdCompania { get; private set; }

    /// <summary>
    /// Identificador del tenant relacionado (IdTenant de otra CompaniaNegocio) (nullable - NULL si es la compañía principal)
    /// NOTA: Este campo referencia a IdTenant de CompaniaNegocio, no a IdCompania directamente
    /// </summary>
    public Guid? IdCompaniaRelacionada { get; private set; }

    /// <summary>
    /// Identificador del rol (campo simple, sin relación FK)
    /// </summary>
    public Guid IdCodigoRol { get; private set; }

    /// <summary>
    /// Código del rol (réplica para no consultar el catálogo)
    /// Ej: SPONSOR, TPA, BROKER, etc.
    /// </summary>
    public string CodigoRol { get; private set; }

    /// <summary>
    /// Nombre descriptivo del rol (réplica para no consultar el catálogo)
    /// </summary>
    public string NombreRol { get; private set; }

    /// <summary>
    /// Identificador de Affinity (nullable)
    /// </summary>
    public int? IdAffinity { get; private set; }

    /// <summary>
    /// Nombre de la carpeta lógica en Azure Blob Storage asociada a este tenant (nullable).
    /// </summary>
    public string? NombreCarpetaBlob { get; private set; }

    // Constructor privado para Entity Framework
    private CompaniaNegocio()
    {
        CodigoRol = string.Empty;
        NombreRol = string.Empty;
    }

    /// <summary>
    /// Constructor para crear una nueva relación de negocio
    /// </summary>
    public CompaniaNegocio(
        Guid idCompania,
        Guid? idCompaniaRelacionada,
        Guid idCodigoRol,
        string codigoRol,
        string nombreRol,
        string usuarioAuditoria)
    {
        if (idCompania == Guid.Empty)
            throw new ArgumentException("El IdCompania es requerido", nameof(idCompania));

        if (idCodigoRol == Guid.Empty)
            throw new ArgumentException("El IdCodigoRol es requerido", nameof(idCodigoRol));

        if (string.IsNullOrWhiteSpace(codigoRol))
            throw new ArgumentException("El código del rol es requerido", nameof(codigoRol));

        if (string.IsNullOrWhiteSpace(nombreRol))
            throw new ArgumentException("El nombre del rol es requerido", nameof(nombreRol));

        IdTenant = Guid.NewGuid();
        IdCompania = idCompania;
        IdCompaniaRelacionada = idCompaniaRelacionada;
        IdCodigoRol = idCodigoRol;
        CodigoRol = codigoRol;
        NombreRol = nombreRol;
        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza la información de la relación de negocio
    /// </summary>
    public void Actualizar(
        Guid? idCompaniaRelacionada,
        Guid idCodigoRol,
        string codigoRol,
        string nombreRol,
        string usuarioAuditoria)
    {
        if (idCodigoRol == Guid.Empty)
            throw new ArgumentException("El IdCodigoRol es requerido", nameof(idCodigoRol));

        if (string.IsNullOrWhiteSpace(codigoRol))
            throw new ArgumentException("El código del rol es requerido", nameof(codigoRol));

        if (string.IsNullOrWhiteSpace(nombreRol))
            throw new ArgumentException("El nombre del rol es requerido", nameof(nombreRol));

        IdCompaniaRelacionada = idCompaniaRelacionada;
        IdCodigoRol = idCodigoRol;
        CodigoRol = codigoRol;
        NombreRol = nombreRol;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza solo los datos del rol (código y nombre)
    /// </summary>
    public void ActualizarRol(
        string codigoRol,
        string nombreRol,
        string usuarioAuditoria)
    {
        if (string.IsNullOrWhiteSpace(codigoRol))
            throw new ArgumentException("El código del rol es requerido", nameof(codigoRol));

        if (string.IsNullOrWhiteSpace(nombreRol))
            throw new ArgumentException("El nombre del rol es requerido", nameof(nombreRol));

        CodigoRol = codigoRol;
        NombreRol = nombreRol;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Desactiva la relación de negocio
    /// </summary>
    public new void Desactivar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }

    /// <summary>
    /// Activa la relación de negocio
    /// </summary>
    public void Activar(string usuarioAuditoria)
    {
        MarcarReactivacion(usuarioAuditoria);
    }

    /// <summary>
    /// Establece el IdAffinity de la relación de negocio
    /// </summary>
    public void EstablecerIdAffinity(int? idAffinity, string usuarioAuditoria)
    {
        IdAffinity = idAffinity;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Establece o limpia el nombre de carpeta en Blob Storage para este negocio.
    /// </summary>
    /// <param name="nombreCarpetaBlob">Segmento de carpeta (sin contenedor ni URL completa); null o vacío deja el campo sin valor.</param>
    /// <param name="usuarioAuditoria">Usuario que realiza el cambio.</param>
    public void EstablecerNombreCarpetaBlob(string? nombreCarpetaBlob, string usuarioAuditoria)
    {
        NombreCarpetaBlob = string.IsNullOrWhiteSpace(nombreCarpetaBlob) ? null : nombreCarpetaBlob.Trim();
        MarcarModificacion(usuarioAuditoria);
    }
}
