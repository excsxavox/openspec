using System.ComponentModel.DataAnnotations;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

/// <summary>
/// Request para obtener planes con precios organizados jerárquicamente
/// </summary>
public record ObtenerPlanesConPreciosRequest(
    [Required(ErrorMessage = "El identificador del sponsor es obligatorio")]
    [Range(1L, long.MaxValue, ErrorMessage = "El identificador del sponsor debe ser mayor a 0")]
    long IdSponsor,
    
    [Required(ErrorMessage = "Debe proporcionar al menos un grupo de productos")]
    [MinLength(1, ErrorMessage = "Debe proporcionar al menos un grupo de productos")]
    List<long> IdGruposProducto,
    
    /// <summary>
    /// Periodicidad opcional: "MENSUAL", "ANUAL" o null para obtener ambas
    /// </summary>
    string? Periodicidad = null
);

/// <summary>
/// Response con planes organizados jerárquicamente por producto, tipo de cobertura y periodicidad
/// </summary>
public record ObtenerPlanesConPreciosResponse(
    long IdSponsor,
    string? NombreSponsor,
    List<PlanAgrupadoDto> PlanesAgrupados,
    int TotalPlanesUnicos,
    List<string> PeriodicidadesDisponibles,
    List<long> IdGruposConsultados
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
    PreciosPorPeriodicidadDto? ContenidoYEstructura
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
