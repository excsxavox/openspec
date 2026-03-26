using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;

/// <summary>
/// Entidad de dominio para Catálogo Detalle
/// </summary>
public class CatalogoDetalle : EntidadAuditable
{
    /// <summary>
    /// Identificador único del detalle del catálogo
    /// </summary>
    public Guid IdCatalogoDetalles { get; private set; }

    /// <summary>
    /// Identificador del catálogo maestro
    /// </summary>
    public Guid IdCatalogos { get; private set; }

    /// <summary>
    /// Identificador del detalle padre (para jerarquía)
    /// </summary>
    public Guid? IdCatalogoDetallePadre { get; private set; }

    /// <summary>
    /// Código del detalle
    /// </summary>
    public string Codigo { get; private set; } = string.Empty;

    /// <summary>
    /// Valor del detalle
    /// </summary>
    public string Valor { get; private set; } = string.Empty;

    /// <summary>
    /// Orden del detalle
    /// </summary>
    public int Orden { get; private set; }

    /// <summary>
    /// Código de Affinity (opcional)
    /// </summary>
    public string? CodigoAffinity { get; private set; }

    /// <summary>
    /// JSON de Affinity (opcional)
    /// </summary>
    public string? JsonAffinity { get; private set; }

    // Constructor privado para Entity Framework
    private CatalogoDetalle()
    {
    }

    /// <summary>
    /// Constructor para crear un nuevo detalle de catálogo
    /// </summary>
    public CatalogoDetalle(DatosCatalogoDetalle datos)
    {
        ArgumentNullException.ThrowIfNull(datos);

        if (datos.IdCatalogos == Guid.Empty)
            throw new ArgumentException("El IdCatalogos es requerido", nameof(datos));

        if (string.IsNullOrWhiteSpace(datos.Codigo))
            throw new ArgumentException("El código del detalle es requerido", nameof(datos));

        if (string.IsNullOrWhiteSpace(datos.Valor))
            throw new ArgumentException("El valor del detalle es requerido", nameof(datos));

        if (datos.Orden < 0)
            throw new ArgumentException("El orden debe ser mayor o igual a cero", nameof(datos));

        IdCatalogoDetalles = Guid.NewGuid();
        IdCatalogos = datos.IdCatalogos;
        Codigo = datos.Codigo;
        Valor = datos.Valor;
        Orden = datos.Orden;
        IdCatalogoDetallePadre = datos.IdCatalogoDetallePadre;
        CodigoAffinity = datos.CodigoAffinity;
        JsonAffinity = datos.JsonAffinity;
        MarcarCreacion(datos.UsuarioAuditoria);
    }

    /// <summary>
    /// Actualiza el valor del detalle
    /// </summary>
    public void ActualizarValor(string valor, string usuarioAuditoria)
    {
        if (string.IsNullOrWhiteSpace(valor))
            throw new ArgumentException("El valor del detalle es requerido", nameof(valor));

        Valor = valor;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza el código del detalle
    /// </summary>
    public void ActualizarCodigo(string codigo, string usuarioAuditoria)
    {
        if (string.IsNullOrWhiteSpace(codigo))
            throw new ArgumentException("El código del detalle es requerido", nameof(codigo));

        Codigo = codigo;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza el orden del detalle
    /// </summary>
    public void ActualizarOrden(int orden, string usuarioAuditoria)
    {
        if (orden < 0)
            throw new ArgumentException("El orden debe ser mayor o igual a cero", nameof(orden));

        Orden = orden;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Establece el detalle padre
    /// </summary>
    public void EstablecerPadre(Guid? idCatalogoDetallePadre, string usuarioAuditoria)
    {
        IdCatalogoDetallePadre = idCatalogoDetallePadre;
        MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Desactiva el detalle
    /// </summary>
    public new void Desactivar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }

    /// <summary>
    /// Reactiva el detalle
    /// </summary>
    public void Reactivar(string usuarioAuditoria)
    {
        MarcarReactivacion(usuarioAuditoria);
    }

    /// <summary>
    /// Actualiza los datos de Affinity
    /// </summary>
    public void ActualizarAffinity(string? codigoAffinity, string? jsonAffinity, string usuarioAuditoria)
    {
        CodigoAffinity = codigoAffinity;
        JsonAffinity = jsonAffinity;
        MarcarModificacion(usuarioAuditoria);
    }

    // Navegación
    public virtual Catalogo? Catalogo { get; set; }
    public virtual CatalogoDetalle? CatalogoDetallePadre { get; set; }
    public virtual ICollection<CatalogoDetalle> CatalogoDetallesHijos { get; set; } = new List<CatalogoDetalle>();

    public sealed record DatosCatalogoDetalle(
        Guid IdCatalogos,
        string Codigo,
        string Valor,
        int Orden,
        Guid? IdCatalogoDetallePadre,
        string UsuarioAuditoria,
        string? CodigoAffinity = null,
        string? JsonAffinity = null);
}

