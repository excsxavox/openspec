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
    string FechaDesde,  // Obligatorio - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
    string FechaHasta,  // Obligatorio - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
    List<string>? Productos = null,      // Filtro opcional: lista de productos
    List<string>? Planes = null,         // Filtro opcional: lista de planes
    List<string>? Sponsors = null,       // Filtro opcional: lista de sponsors
    List<string>? Vendedores = null      // Filtro opcional: lista de vendedores
);

/// <summary>
/// Item individual de resultado de Reporte de Ventas
/// Contiene solo los campos necesarios para el reporte en el orden especificado
/// Las fechas se devuelven formateadas como string: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
/// </summary>
public record ReporteVentasItemDto(
    string? Sucursal,                    // 1. SUCURSAL
    string? IdentificacionVendedor,     // 2. ID. VENDEDOR
    string? Vendedor,                   // 3. VENDEDOR
    string? IdentificacionCliente,      // 4. ID. CLIENTE
    string? Cliente,                     // 5. CLIENTE
    string? Certificado,                 // 6. CERTIFICADO
    string? PrimerPago,                  // 7. PRIMER PAGO (Formato: dd/MM/yyyy HH:mm:ss)
    string? FormaPago,                   // 8. FORMA PAGO
    string? Cuenta,                      // 9. CUENTA
    string? CmpFechaVenta,               // 10. FECHA VENTA (Formato: dd/MM/yyyy HH:mm:ss)
    string? TipoVenta,                   // 11. TIPO VENTA
    string? Estado,                       // 12. ESTADO
    decimal? MontoPago,                  // 13. MONTO PAGO
    string? Producto                     // 14. PRODUCTO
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
    string FechaDesde,  // Obligatorio - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
    string FechaHasta,  // Obligatorio - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
    List<string>? Productos = null,      // Filtro opcional: lista de productos
    List<string>? Planes = null,         // Filtro opcional: lista de planes
    List<string>? Sponsors = null,       // Filtro opcional: lista de sponsors
    List<string>? Vendedores = null      // Filtro opcional: lista de vendedores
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
