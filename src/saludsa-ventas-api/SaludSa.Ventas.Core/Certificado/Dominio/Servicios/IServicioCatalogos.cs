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
    /// Obtiene un detalle de catálogo por IdCatalogoDetalles. Devuelve (Valor, IdCatalogoDetallePadre) o null si no existe.
    /// </summary>
    Task<(string Valor, Guid? IdCatalogoDetallePadre)?> ObtenerDetalleCatalogoPorIdAsync(Guid idCatalogoDetalles, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el IdCatalogoDetalles (GUID) de una variable por su código dentro de un catálogo.
    /// Resuelve ej. "COMPLETADO" en catálogo "estadoVenta" -> GUID correspondiente.
    /// </summary>
    Task<string?> ObtenerIdCatalogoDetallePorCodigoVariableAsync(
        string codigoCatalogo,
        string codigoVariable,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el CodigoVariable (ej. "VIGENTE", "COMPLETADO") que existe en el catálogo para filtrar.
    /// Ventas.IdCatEstado puede almacenar el Codigo, no el GUID.
    /// </summary>
    Task<string?> ObtenerCodigoVariableParaFiltroAsync(
        string codigoCatalogo,
        string codigoBuscado,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene todos los valores posibles para filtrar por estado: CodigoVariable y IdCatalogoDetalles (GUID).
    /// Ventas.IdCatEstado puede almacenar código o GUID según la fuente; este método devuelve ambos para cubrir ambos casos.
    /// </summary>
    Task<List<string>> ObtenerValoresEstadoParaFiltroAsync(
        string codigoCatalogo,
        IEnumerable<string> codigosBuscados,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los IdCatalogoDetalles del catálogo ESTADOS_CONTRATO cuyos IdCatalogoDetallePadre
    /// están en la lista de IDs del catálogo ESTADOS_CONTRATO_RESUMIDO. Usado para filtrar ventas por estado
    /// cuando el cliente envía IDs de estados resumidos.
    /// </summary>
    /// <param name="idsEstadosResumido">IDs (GUID) de CatalogoDetalles del catálogo ESTADOS_CONTRATO_RESUMIDO.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista de IdCatalogoDetalles (como string) del catálogo ESTADOS_CONTRATO para usar en IdsCatEstado.</returns>
    Task<List<string>> ObtenerIdsEstadoContratoPorIdsResumidoAsync(
        IEnumerable<Guid> idsEstadosResumido,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los detalles del catálogo ESTADOS_CONTRATO que tienen IdCatalogoDetallePadre (para join con ESTADOS_CONTRATO_RESUMIDO).
    /// </summary>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista de detalles con IdCatalogoDetalles, Codigo, Valor e IdCatalogoDetallePadre.</returns>
    Task<IReadOnlyList<DetalleEstadoContratoConPadre>> ObtenerDetallesEstadosContratoConPadreAsync(
        string codigo,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el detalle del catálogo ESTADOS_CONTRATO cuyo CodigoAffinity coincide con el contract_status_id de Affinity.
    /// Equivale a: SELECT IdCatalogoDetalles, Codigo, Valor FROM [Sistema].[CatalogoDetalles]
    /// WHERE CodigoAffinity = @codigoAffinityValue AND IdCatalogos = (SELECT IdCatalogos FROM Catalogo WHERE Codigo = 'ESTADOS_CONTRATO').
    /// </summary>
    /// <param name="codigoAffinityValue">Valor de contract_status_id (ej. "1"); coincide con CatalogoDetalles.CodigoAffinity.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>IdCatalogoDetalles (GUID), Codigo y Valor del detalle; null si no se encuentra.</returns>
    Task<DetalleEstadoContratoPorCodigoAffinity?> ObtenerDetalleEstadoContratoPorCodigoAffinityAsync(
        string codigoAffinityValue,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un plan específico por su ID y el ID de la empresa desde el catálogo de planes.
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
    /// Obtiene el IdGrupoProducto (numérico, ej. de planes/Affinity) definido en un detalle de catálogo.
    /// Se busca por <paramref name="codigoVariable"/>; el id se toma de CodigoAffinity o, si no parsea, de Descripcion.
    /// </summary>
    /// <param name="codigoCatalogo">Código del catálogo maestro.</param>
    /// <param name="codigoVariable">CodigoVariable del detalle (ej. FAMILIA_PROTEGIDA_NOMINA).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Id numérico o null si no existe el catálogo, la variable o no hay entero válido.</returns>
    Task<int?> ObtenerIdGrupoProductoCatalogoPorCodigoVariableAsync(
        string codigoCatalogo,
        string codigoVariable,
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
    /// <summary>
    /// URL o ruta de coberturas (ej: /servialamo/FA/coberturas.html)
    /// </summary>
    public string? Coverages { get; init; }
    /// <summary>
    /// URL o ruta de servicios de asistencia (ej: /servialamo/FA/asistencias.htm)
    /// </summary>
    public string? AssistanceServices { get; init; }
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
/// Detalle del catálogo ESTADOS_CONTRATO con padre (para resolver estado resumido).
/// </summary>
public record DetalleEstadoContratoConPadre
{
    /// <summary>Id del detalle en ESTADOS_CONTRATO.</summary>
    public Guid IdCatalogoDetalles { get; init; }
    /// <summary>Código del detalle.</summary>
    public string? Codigo { get; init; }
    /// <summary>Valor/descripción del detalle.</summary>
    public string? Valor { get; init; }
    /// <summary>Id del detalle padre en ESTADOS_CONTRATO_RESUMIDO.</summary>
    public Guid? IdCatalogoDetallePadre { get; init; }
}

/// <summary>
/// Detalle del catálogo ESTADOS_CONTRATO obtenido por CodigoAffinity (contract_status_id de Affinity).
/// </summary>
public record DetalleEstadoContratoPorCodigoAffinity
{
    /// <summary>Id del detalle en ESTADOS_CONTRATO.</summary>
    public Guid IdCatalogoDetalles { get; init; }
    /// <summary>Código del detalle.</summary>
    public string? Codigo { get; init; }
    /// <summary>Valor/descripción del detalle.</summary>
    public string? Valor { get; init; }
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

    /// <summary>
    /// ID del detalle padre en el catálogo (si este detalle es hijo).
    /// </summary>
    public Guid? IdCatalogoDetallePadre { get; init; }

    /// <summary>
    /// Código o GUID de Affinity asociado al detalle (para resolver EstadoAffinity cuando no coincide con IdCatalogoDetalles).
    /// </summary>
    public string? CodigoAffinity { get; init; }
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







