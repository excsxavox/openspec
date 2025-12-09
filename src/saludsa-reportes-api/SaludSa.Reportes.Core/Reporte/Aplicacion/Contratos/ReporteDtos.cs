namespace Reportes.Aplicacion.DTOs;

#region DTOs Base de Reportes

public record ReporteDto(
    Guid Id,
    string Titulo,
    string Descripcion,
    DateTime FechaCreacion,
    DateTime? FechaGeneracion,
    string Estado
);

public record CrearReporteDto(
    string Titulo,
    string Descripcion
);

#endregion

#region DTOs para Filtros Compartidos

/// <summary>
/// Opciones disponibles para filtro de Sponsors
/// </summary>
public record SponsorFiltroDto(
    string Id,
    string Codigo,
    string Nombre
);

/// <summary>
/// Opciones disponibles para filtro de Tipos de Producto
/// </summary>
public record TipoProductoFiltroDto(
    string Id,
    string Nombre
);

/// <summary>
/// Opciones disponibles para filtro de Productos
/// </summary>
public record ProductoFiltroDto(
    string Id,
    string Codigo,
    string Nombre,
    string TipoProductoId
);

/// <summary>
/// Opciones disponibles para filtro de Planes
/// </summary>
public record PlanFiltroDto(
    string Id,
    string Codigo,
    string Nombre,
    string ProductoId
);

/// <summary>
/// Opciones disponibles para filtro de Agencias
/// </summary>
public record AgenciaFiltroDto(
    string Id,
    string Codigo,
    string Nombre,
    string Ciudad,
    string Provincia
);

/// <summary>
/// Opciones disponibles para filtro de Ciudades
/// </summary>
public record CiudadFiltroDto(
    string Nombre
);

/// <summary>
/// Opciones disponibles para filtro de Provincias
/// </summary>
public record ProvinciaFiltroDto(
    string Nombre
);

#endregion

#region Reporte de Ventas - DTOs

/// <summary>
/// Respuesta con todas las opciones de filtros para Reporte de Ventas
/// </summary>
public record ReporteVentasFiltrosDto(
    List<SponsorFiltroDto> Sponsors,
    List<TipoProductoFiltroDto> TiposProducto,
    List<ProductoFiltroDto> Productos,
    List<PlanFiltroDto> Planes,
    List<AgenciaFiltroDto> Agencias,
    List<CiudadFiltroDto> Ciudades,
    List<ProvinciaFiltroDto> Provincias
);

/// <summary>
/// Request para consultar Reporte de Ventas (solo filtros, sin paginación)
/// La paginación se maneja mediante query parameters en la URL (?pagina=1&tamanoPagina=25)
/// </summary>
public record ReporteVentasConsultaRequest(
    List<string>? SponsorIds,
    string? TipoProductoId,
    string? ProductoId,
    string? PlanId,
    string? AgenciaId,
    string? Ciudad,
    string? Provincia,
    DateTime? FechaDesde,
    DateTime? FechaHasta
);

/// <summary>
/// Item individual de resultado de Reporte de Ventas
/// Según requerimientos: Sucursal/Agencia, ID Vendedor, Nombre Vendedor, ID Cliente, Nombre Cliente,
/// Número de Certificado, Primer pago, Forma de pago, Tipo de cliente, Fecha venta, Tipo de venta,
/// Estado, Monto de pago, Producto (Plan)
/// </summary>
public record ReporteVentasItemDto(
    string SucursalAgencia,
    string IdVendedor,
    string NombreVendedor,
    string IdCliente,
    string NombreCliente,
    string NumeroCertificado,
    DateTime? PrimerPago,
    string FormaPago,
    string TipoCliente,
    DateTime FechaVenta,
    string TipoVenta,
    string Estado,
    decimal MontoPago,
    string ProductoPlan
);

/// <summary>
/// Información de paginación
/// </summary>
public record PaginacionDto(
    int TotalRegistros,
    int PaginaActual,
    int TamanoPagina,
    int TotalPaginas
);

/// <summary>
/// Respuesta paginada de Reporte de Ventas
/// </summary>
public record ReporteVentasConsultaResponse(
    List<ReporteVentasItemDto> Datos,
    PaginacionDto Paginado
);

/// <summary>
/// Request para exportar Reporte de Ventas
/// </summary>
public record ReporteVentasExportarRequest(
    List<string>? SponsorIds,
    string? TipoProductoId,
    string? ProductoId,
    string? PlanId,
    string? AgenciaId,
    string? Ciudad,
    string? Provincia,
    DateTime? FechaDesde,
    DateTime? FechaHasta
);

#endregion

#region Reporte Total - DTOs

/// <summary>
/// Respuesta con todas las opciones de filtros para Reporte Total
/// </summary>
public record ReporteTotalFiltrosDto(
    List<SponsorFiltroDto> Sponsors,
    List<TipoProductoFiltroDto> TiposProducto,
    List<ProductoFiltroDto> Productos,
    List<PlanFiltroDto> Planes,
    List<AgenciaFiltroDto> Agencias,
    List<CiudadFiltroDto> Ciudades,
    List<ProvinciaFiltroDto> Provincias,
    List<TipoFechaDto> TiposFecha
);

/// <summary>
/// Tipo de fecha para filtrado
/// </summary>
public record TipoFechaDto(
    string Codigo,
    string Nombre
);

/// <summary>
/// Request para contar registros de Reporte Total
/// </summary>
public record ReporteTotalContarRequest(
    List<string>? SponsorIds,
    string? TipoProductoId,
    string? ProductoId,
    string? PlanId,
    string? AgenciaId,
    string? Ciudad,
    string? Provincia,
    string TipoFecha, // "venta" o "cobro"
    DateTime? FechaDesde,
    DateTime? FechaHasta
);

/// <summary>
/// Respuesta con conteo de registros
/// </summary>
public record ReporteTotalContarResponse(
    int TotalRegistros,
    string Mensaje
);

/// <summary>
/// Request para exportar Reporte Total
/// </summary>
public record ReporteTotalExportarRequest(
    List<string>? SponsorIds,
    string? TipoProductoId,
    string? ProductoId,
    string? PlanId,
    string? AgenciaId,
    string? Ciudad,
    string? Provincia,
    string TipoFecha, // "venta" o "cobro"
    DateTime? FechaDesde,
    DateTime? FechaHasta
);

/// <summary>
/// Item individual de resultado de Reporte Total (27 campos)
/// </summary>
public record ReporteTotalItemDto(
    // Información Básica del Contrato (13 campos)
    string Sponsor,
    string TipoProducto,
    string Producto,
    string Plan,
    string Agencia,
    string Ciudad,
    string Provincia,
    string Ejecutivo,
    string Identificacion,
    string Titular,
    DateTime FechaVenta,
    DateTime VigenciaDesde,
    DateTime VigenciaHasta,
    
    // Información Financiera (5 campos)
    decimal Prima,
    string FormaPago,
    decimal TotalPagado,
    decimal ValoresDevueltos,
    DateTime? FechaUltimoCobro,
    
    // Información Operacional (5 campos)
    DateTime? FechaDigitalizacion,
    string EstadoContrato,
    DateTime? UltimaFechaDevolucion,
    int NumeroPagos,
    int NumeroDevoluciones,
    
    // Información Adicional (4 campos)
    string Aseguradora,
    string Broker,
    string TipoCliente,
    string MetodoPagoFrecuente
);

#endregion

#region DTOs de Respuesta Común

/// <summary>
/// Respuesta genérica para operaciones exitosas
/// </summary>
public record RespuestaExitosaDto(
    string Mensaje,
    object? Datos = null
);

/// <summary>
/// Respuesta genérica para errores
/// </summary>
public record RespuestaErrorDto(
    string Mensaje,
    List<string>? Errores = null
);

#endregion
