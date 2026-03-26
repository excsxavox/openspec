using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;

/// <summary>
/// Entidad de dominio para Catálogo
/// </summary>
public class Catalogo : EntidadAuditable
{
    /// <summary>
    /// Identificador único del catálogo
    /// </summary>
    public Guid IdCatalogos { get; private set; }

    /// <summary>
    /// Identificador de la compañía (opcional)
    /// </summary>
    public Guid? IdCompania { get; private set; }

    /// <summary>
    /// Código único del catálogo
    /// </summary>
    public string Codigo { get; private set; } = string.Empty;

    /// <summary>
    /// Valor del catálogo
    /// </summary>
    public string Valor { get; private set; } = string.Empty;

    // Constructor privado para Entity Framework
    private Catalogo()
    {
    }

    /// <summary>
    /// Constructor para crear un nuevo catálogo
    /// </summary>
    public Catalogo(
        Guid? idCompania,
        string codigo,
        string valor,
        string usuarioAuditoria)
    {
        if (idCompania.HasValue && idCompania.Value == Guid.Empty)
            throw new ArgumentException("El IdCompania no puede ser vacío si se proporciona", nameof(idCompania));

        if (string.IsNullOrWhiteSpace(codigo))
            throw new ArgumentException("El código del catálogo es requerido", nameof(codigo));

        if (string.IsNullOrWhiteSpace(valor))
            throw new ArgumentException("El valor del catálogo es requerido", nameof(valor));

        IdCatalogos = Guid.NewGuid();
        IdCompania = idCompania;
        Codigo = codigo;
        Valor = valor;
        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza el valor del catálogo
    /// </summary>
    public void ActualizarValor(string valor, string usuarioAuditoria)
    {
        if (string.IsNullOrWhiteSpace(valor))
            throw new ArgumentException("El valor del catálogo es requerido", nameof(valor));

        Valor = valor;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza el código del catálogo
    /// </summary>
    public void ActualizarCodigo(string codigo, string usuarioAuditoria)
    {
        if (string.IsNullOrWhiteSpace(codigo))
            throw new ArgumentException("El código del catálogo es requerido", nameof(codigo));

        Codigo = codigo;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Desactiva el catálogo
    /// </summary>
    public new void Desactivar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }

    /// <summary>
    /// Reactiva el catálogo
    /// </summary>
    public void Reactivar(string usuarioAuditoria)
    {
        MarcarReactivacion(usuarioAuditoria);
    }

    // Navegación
    public virtual ICollection<CatalogoDetalle> CatalogoDetalles { get; set; } = new List<CatalogoDetalle>();
}

