using System.ComponentModel.DataAnnotations;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

/// <summary>
/// Request para obtener planes con precios organizados jerárquicamente
/// </summary>
public record ObtenerPlanesConPreciosRequest(
    [Required(ErrorMessage = "El identificador del sponsor es obligatorio")]
    [Range(1L, long.MaxValue, ErrorMessage = "El identificador del sponsor debe ser mayor a 0")]
    long IdSponsor,
    
    /// <summary>
    /// Lista de IDs de grupos de productos. Opcional si se proporciona TipoIdentificacion.
    /// Si no se proporciona, se obtienen automáticamente de los planes filtrados por TipoIdentificacion.
    /// </summary>
    List<long>? IdGruposProducto = null,
    
    /// <summary>
    /// Periodicidad opcional: "MENSUAL", "ANUAL" o null para obtener ambas
    /// </summary>
    string? Periodicidad = null,
    
    /// <summary>
    /// Tipo de identificación para filtrar planes por allowed_identification_types:
    /// 1 = Cédula, 2 = RUC, 3 = Pasaporte
    /// Si se proporciona, se filtran los planes que incluyan este tipo en su allowed_identification_types
    /// </summary>
    int? TipoIdentificacion = null,
    /// <summary>
    /// Si true (por defecto), solo planes/grupos con is_available_for_form/activo. Si false, todos (activos e inactivos).
    /// Por defecto true para no romper clientes que no envían el campo (comportamiento ya desplegado).
    /// </summary>
    bool? SoloActivos = true
);

/// <summary>
/// Response con planes organizados jerárquicamente por producto, tipo de cobertura y periodicidad
/// </summary>
public record ObtenerPlanesConPreciosResponse(
    long IdSponsor,
    string? NombreSponsor,
    /// <summary>
    /// Información completa de los grupos de productos disponibles
    /// </summary>
    List<GrupoProductoConPlanesDto> GruposProducto,
    List<PlanAgrupadoDto> PlanesAgrupados,
    int TotalPlanesUnicos,
    List<string> PeriodicidadesDisponibles,
    List<long> IdGruposConsultados,
    /// <summary>
    /// Tipo de identificación utilizado para filtrar (si se proporcionó)
    /// </summary>
    int? TipoIdentificacionFiltrado = null
);

/// <summary>
/// Información completa de un grupo de producto con sus planes
/// </summary>
public record GrupoProductoConPlanesDto(
    long Id,
    string? Codigo,
    string Nombre,
    string? Descripcion,
    int Orden,
    bool Activo,
    string? TipoCliente,
    int CantidadProductos,
    /// <summary>
    /// Metadata adicional del grupo (tipoProducto, requiereDigitalizacion, etc.)
    /// </summary>
    GrupoProductoMetadataDto? Metadata
);

/// <summary>
/// Metadata del grupo de producto
/// </summary>
public record GrupoProductoMetadataDto(
    string? TipoProducto,
    bool? RequiereDigitalizacion
);

/// <summary>
/// Plan agrupado con sus variantes de precios por tipo de cobertura y periodicidad
/// </summary>
public record PlanAgrupadoDto(
    /// <summary>
    /// Nombre base del plan (ej: "OPCIÓN 1 CON EDIFICACIÓN")
    /// </summary>
    string NombrePlan,
    
    long ProductoId,
    string? NombreProducto,
    string? NombreComercialProducto,
    string? CodigoProducto,
    
    long GrupoProductoId,
    string? NombreGrupoProducto,
    
    string? TipoCliente,
    string? TipoProducto,
    
    /// <summary>
    /// Indica si el plan requiere digitalización (proviene de is_digitalization_required del catálogo externo).
    /// </summary>
    bool? RequiereDigitalizacion,
    
    /// <summary>
    /// Variantes de precios organizadas por tipo de cobertura
    /// </summary>
    VariantesPreciosDto Variantes,
    
    /// <summary>
    /// URL o ruta de coberturas (ej: "/servialamo/FA/coberturas.html")
    /// </summary>
    string? Coverages,
    
    /// <summary>
    /// URL o ruta de servicios de asistencia (ej: "/servialamo/FA/asistencias.html")
    /// </summary>
    string? AssistanceServices
);

/// <summary>
/// Variantes de precios por tipo de cobertura (Contenido, Estructura, Contenido+Estructura)
/// </summary>
public record VariantesPreciosDto(
    /// <summary>
    /// Precio solo para contenido (is_content_covered=true, is_structure_covered=false)
    /// </summary>
    PreciosPorPeriodicidadDto? Contenido,
    
    /// <summary>
    /// Precio solo para estructura (is_content_covered=false, is_structure_covered=true)
    /// </summary>
    PreciosPorPeriodicidadDto? Estructura,
    
    /// <summary>
    /// Precio para contenido + estructura (is_content_covered=true, is_structure_covered=true)
    /// </summary>
    PreciosPorPeriodicidadDto? ContenidoEstructura
);

/// <summary>
/// Precios por periodicidad (Mensual y/o Anual)
/// </summary>
public record PreciosPorPeriodicidadDto(
    DetallePrecioPlanDto? Mensual,
    DetallePrecioPlanDto? Anual
);

/// <summary>
/// Detalle del precio de un plan específico
/// </summary>
public record DetallePrecioPlanDto(
    long PlanId,
    string NombrePlan,
    string? CodigoPlan,
    decimal Precio,
    int PeriodicidadId,
    string PeriodicidadNombre,
    bool Disponible,
    int? EdadMinimaIngreso,
    int? EdadMaximaIngreso,
    int? EdadMaximaPermanencia
);

/// <summary>
/// Resultado de la operación de obtener planes con precios
/// </summary>
public record ObtenerPlanesConPreciosResultado(
    bool Exitoso,
    ObtenerPlanesConPreciosResponse? Data = null,
    string? MensajeError = null,
    List<string>? Errores = null
);
