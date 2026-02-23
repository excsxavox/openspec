namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Servicio para obtener catálogos del microservicio de Catalogos
/// </summary>
public interface IServicioCatalogos
{
    /// <summary>
    /// Obtiene un catálogo completo (maestro + detalles) por su código
    /// </summary>
    Task<CatalogoCompleto?> ObtenerCatalogoCompletoAsync(
        string codigo,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un plan específico desde el catálogo de planes.
    /// Se debe validar por los tres identificadores (IdPlan, IdProducto, IdGrupoProducto) cuando se disponga de ellos
    /// para obtener la fila correcta de cobertura (estructura/contenido).
    /// </summary>
    /// <param name="idProducto">Opcional. Si se indica junto con idGrupoProducto, se filtra por los 3 IDs.</param>
    /// <param name="idGrupoProducto">Opcional. Si se indica junto con idProducto, se filtra por los 3 IDs.</param>
    Task<PlanDetalle?> ObtenerPlanPorIdAsync(
        long planId,
        long empresaId,
        int? idProducto = null,
        int? idGrupoProducto = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene información completa de planes con productos y grupos de productos por sponsorId
    /// </summary>
    Task<Dictionary<int, PlanCompletoInfo>> ObtenerPlanesCompletosAsync(
        long sponsorId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los nombres de zonas y lugares por sus IDs desde el catálogo de zonificación
    /// </summary>
    Task<(Dictionary<Guid, string> NombresZonas, Dictionary<Guid, string> NombresLugares)> ObtenerNombresZonificacionAsync(
        IEnumerable<Guid> idsZonas,
        IEnumerable<Guid> idsLugares,
        long sponsorId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Información completa de un plan incluyendo producto y grupo de producto
/// </summary>
public record PlanCompletoInfo
{
    public long PlanId { get; init; }
    public string PlanNombre { get; init; } = string.Empty;
    public int ProductoId { get; init; }
    public string? ProductoNombre { get; init; }
    public int? GrupoProductoId { get; init; }
    public string? GrupoProductoNombre { get; init; }
}

/// <summary>
/// Representa un catálogo completo con su maestro y detalles
/// </summary>
public record CatalogoCompleto
{
    public string Codigo { get; init; } = string.Empty;
    public List<CatalogoVariable> Variables { get; init; } = new();
}

/// <summary>
/// Representa una variable del catálogo (detalle)
/// </summary>
public record CatalogoVariable
{
    /// <summary>
    /// Código de la variable (ej: @prmNombres, @prmPlan)
    /// </summary>
    public string CodigoVariable { get; init; } = string.Empty;

    /// <summary>
    /// ID del detalle del catálogo (GUID)
    /// </summary>
    public Guid? IdCatalogoDetalles { get; init; }

    /// <summary>
    /// Descripción o valor de referencia
    /// </summary>
    public string Descripcion { get; init; } = string.Empty;

    /// <summary>
    /// Orden de la variable
    /// </summary>
    public int Orden { get; init; }

    /// <summary>
    /// Indica si está activa
    /// </summary>
    public bool EstaActiva { get; init; }
}

/// <summary>
/// Representa un plan de producto obtenido del catálogo de planes.
/// </summary>
public record PlanDetalle
{
    public long Id { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public decimal Precio { get; init; }
    public string? CodigoImagen { get; init; }
    public List<Cobertura> Coberturas { get; init; } = new();
    /// <summary>
    /// HTML de coberturas si viene directamente desde el catálogo (en lugar de lista de objetos)
    /// </summary>
    public string? HtmlCoberturas { get; init; }
    /// <summary>
    /// Indica si el plan cubre contenido (is_content_covered del catálogo)
    /// </summary>
    public bool? IsContentCovered { get; init; }
    /// <summary>
    /// Indica si el plan cubre estructura (is_structure_covered del catálogo)
    /// </summary>
    public bool? IsStructureCovered { get; init; }
}

/// <summary>
/// Representa una cobertura dentro de un plan.
/// </summary>
public record Cobertura
{
    public string Nombre { get; init; } = string.Empty;
    public string Limite { get; init; } = string.Empty;
    public string? AseguradoCubierto { get; init; }
}







