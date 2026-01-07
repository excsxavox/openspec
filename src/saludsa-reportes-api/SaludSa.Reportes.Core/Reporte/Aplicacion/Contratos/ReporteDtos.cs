using System.Text.Json;
using System.Text.Json.Serialization;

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
)
{
    /// <summary>
    /// Atrapa cualquier campo adicional enviado en el JSON del request (Filtros Dinámicos)
    /// </summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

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
)
{
    /// <summary>
    /// Atrapa cualquier campo adicional enviado en el JSON del request (Filtros Dinámicos)
    /// </summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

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
/// Request para consultar Reporte Total (solo filtros, sin paginación)
/// La paginación se maneja mediante query parameters en la URL (?pagina=1&tamanoPagina=25)
/// </summary>
public record ReporteTotalConsultaRequest(
    string FechaDesde,  // Obligatorio - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
    string FechaHasta,  // Obligatorio - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
    List<string>? Sponsors = null,       // Filtro opcional: lista de sponsors (CmpNickUsuario)
    List<string>? GruposProducto = null  // Filtro opcional: lista de IDs de grupos de producto
);

/// <summary>
/// Request para exportar Reporte Total
/// </summary>
public record ReporteTotalExportarRequest(
    string FechaDesde,  // Obligatorio - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
    string FechaHasta,  // Obligatorio - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
    List<string>? Sponsors = null,       // Filtro opcional: lista de sponsors (CmpNickUsuario)
    List<string>? GruposProducto = null  // Filtro opcional: lista de IDs de grupos de producto
);

/// <summary>
/// Item individual de resultado de Reporte Total
/// Campos basados en el SQL proporcionado, respetando los nombres de la BDD
/// Las fechas se devuelven formateadas como string: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
/// </summary>
public record ReporteTotalItemDto(
    // Datos Identificación (5 campos)
    string? TipoIdentificacion,        // CLI.CMP_TIPO_IDENTIFICACION
    string? Identificacion,            // CLI.CMP_IDENTIFICACION
    string? NombresApellidos,          // CLI.CMP_NOMBRE_COMPLETO
    string? NumeroCertificado,         // HECHOS.CMP_N_CERTIFICADO
    string? Nacionalidad,             // CLI.PAIS
    
    // Datos Comerciales (3 campos)
    string? Agencia,                   // AGE.NOMBRE_AGENCIA
    string? CedulaEjecutivo,           // EJE.CMP_IDENTIFICACION_USUARIO
    string? EjecutivoSponsor,          // EJE.CMP_NICK_USUARIO
    string? CargoEjecutivo,            // EJE.CMP_PERFIL
    
    // Métricas Financieras (5 campos)
    long? CuotasCobradas,              // PAGOS.CUOTAS_COBRADAS
    long? CuotasDevueltas,             // PAGOS.CUOTAS_DEVUELTAS
    string? FechaCoberturaDesde,       // HECHOS.FECHA_VIGENCIA
    string? FechaRealPrimerPago,       // PAGOS.FECHA_PRIMER_PAGO
    string? FechaRealUltimoPago,       // PAGOS.FECHA_ULTIMO_PAGO
    
    // Estados y Fechas (6 campos)
    string? Estado,                     // HECHOS.ESTADO_DESCRIPCION
    long? Citas,                        // SERV.TOTAL_CITAS
    long? Quejas,                       // SERV.TOTAL_QUEJAS
    string? FechaCoberturaHasta,       // HECHOS.FECHA_HASTA
    string? FechaCancelacion,          // HECHOS.CMP_FECHA_CANCELACION
    string? MotivoCancelacion,         // HECHOS.MOTIVO_CANCELACION
    
    // Información Adicional (5 campos)
    string? TipoVenta,                  // HECHOS.TIPO_VENTA
    string? CedulaTitularPagador,       // TIT.TITULAR_IDENTIFICACION
    string? TitularPagador,            // TIT.TITULAR_NOMBRE
    string? Producto,                   // PRO.CMP_PRODUCTO
    string? PlanProducto,               // PRO.CMP_PLAN_PRODUCTO
    string? FechaActivacionPlan,        // PRO.CMP_FECHA_INICIO_VENTAS
    
    // Otros (3 campos)
    string? FechaDigitalizacion,        // HECHOS.FECHA_DIGITALIZACION
    decimal? ValoresDevueltos,         // DEV.VALORES_DEVUELTOS
    string? UltimaFechaDevolucion      // DEV.ULTIMA_FECHA_DEVOLUCION
);

/// <summary>
/// Respuesta paginada de Reporte Total
/// </summary>
public record ReporteTotalConsultaResponse(
    List<ReporteTotalItemDto> Datos,
    PaginacionDto Paginado
);

#endregion

#region Reporte de Cancelaciones - DTOs

/// <summary>
/// Respuesta con todas las opciones de filtros para Reporte de Cancelaciones
/// </summary>
public record ReporteCancelacionesFiltrosDto(
    List<SponsorFiltroDto> Sponsors,
    List<TipoProductoFiltroDto> TiposProducto,
    List<ProductoFiltroDto> Productos,
    List<PlanFiltroDto> Planes,
    List<AgenciaFiltroDto> Agencias,
    List<CiudadFiltroDto> Ciudades,
    List<ProvinciaFiltroDto> Provincias
);

/// <summary>
/// Request para consultar Reporte de Cancelaciones (solo filtros, sin paginación)
/// La paginación se maneja mediante query parameters en la URL (?pagina=1&tamanoPagina=25)
/// </summary>
public record ReporteCancelacionesConsultaRequest(
    string FechaDesde,  // Obligatorio - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
    string FechaHasta,  // Obligatorio - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
    List<string>? GruposProducto = null,  // Filtro opcional: lista de grupos de producto
    List<string>? Productos = null,       // Filtro opcional: lista de productos
    List<string>? Planes = null,          // Filtro opcional: lista de planes
    List<string>? Sponsors = null,        // Filtro opcional: lista de sponsors (IDs)
    List<string>? Vendedores = null,     // Filtro opcional: lista de vendedores (IDs)
    int? TipoReporte = null              // 1=Automáticas, 2=Retenidas, null/ambos=Consolidado
)
{
    /// <summary>
    /// Atrapa cualquier campo adicional enviado en el JSON del request (Filtros Dinámicos - Zonificación)
    /// </summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

/// <summary>
/// Item individual de resultado de Reporte de Cancelaciones
/// Contiene los campos necesarios para el reporte según el requerimiento
/// Las fechas se devuelven formateadas como string: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
/// </summary>
public record ReporteCancelacionesItemDto(
    string? ResponsableCancelacion,      // 1. RESPONSABLE CANCELACIÓN
    string? Sponsor,                      // 2. SPONSOR
    string? CmpNombreGrupoProducto,      // 3. GRUPO PRODUCTO
    string? CmpProducto,                  // 4. PRODUCTO
    string? CmpPlanProducto,              // 5. PLAN
    string? NumeroCertificado,            // 6. NUM. CERTIFICADO
    string? IdentificacionTitular,        // 7. IDENTIFICACIÓN TITULAR
    string? NombreTitular,                // 8. NOMBRE TITULAR
    string? FechaVenta,                   // 9. FECHA VENTA (Formato: dd/MM/yyyy HH:mm:ss)
    long? CuotasCobradas,                  // 10. CUOTAS COBRADAS
    string? IdentificacionVendedor,       // 11. IDENTIFICACIÓN VENDEDOR
    string? NombreVendedor,               // 12. NOMBRE VENDEDOR
    string? IdJson,                        // 13. ZONIFICACIÓN (JSON completo desde ID_JSON)
    string? Estado,                        // 14. ESTADO
    string? FechaRegistro,                 // 15. FECHA REGISTRO (Formato: dd/MM/yyyy HH:mm:ss)
    string? MotivoCancelacion,             // 16. MOTIVO CANCELACIÓN
    string? Observaciones,                 // 17. OBSERVACIONES
    string? Canal                          // 18. CANAL
);

/// <summary>
/// Request para exportar Reporte de Cancelaciones
/// </summary>
public record ReporteCancelacionesExportarRequest(
    string FechaDesde,  // Obligatorio - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
    string FechaHasta,  // Obligatorio - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
    List<string>? GruposProducto = null,  // Filtro opcional: lista de grupos de producto
    List<string>? Productos = null,       // Filtro opcional: lista de productos
    List<string>? Planes = null,          // Filtro opcional: lista de planes
    List<string>? Sponsors = null,        // Filtro opcional: lista de sponsors (IDs)
    List<string>? Vendedores = null,      // Filtro opcional: lista de vendedores (IDs)
    int? TipoReporte = null               // 1=Automáticas, 2=Retenidas, null/ambos=Consolidado
)
{
    /// <summary>
    /// Atrapa cualquier campo adicional enviado en el JSON del request (Filtros Dinámicos - Zonificación)
    /// </summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

#endregion

#region Reporte de Ventas y Desempeño - DTOs

/// <summary>
/// Respuesta con todas las opciones de filtros para Reporte de Ventas y Desempeño
/// </summary>
public record ReporteVentasDesempenoFiltrosDto(
    List<SponsorFiltroDto> Sponsors,
    List<TipoProductoFiltroDto> TiposProducto,
    List<ProductoFiltroDto> Productos,
    List<PlanFiltroDto> Planes
);

/// <summary>
/// Request para consultar Reporte de Ventas y Desempeño (solo filtros, sin paginación)
/// La paginación se maneja mediante query parameters en la URL (?pagina=1&tamanoPagina=25)
/// </summary>
public record ReporteVentasDesempenoConsultaRequest(
    string FechaDesde,  // Obligatorio - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
    string FechaHasta,  // Obligatorio - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
    List<string>? Productos = null,      // Filtro opcional: lista de productos
    List<string>? Planes = null,         // Filtro opcional: lista de planes
    List<string>? Sponsors = null,       // Filtro opcional: lista de sponsors
    List<string>? Vendedores = null      // Filtro opcional: lista de identificaciones de vendedores/asesores
)
{
    /// <summary>
    /// Atrapa cualquier campo adicional enviado en el JSON del request (Filtros Dinámicos)
    /// Usado para zonificación (región, ciudad, agencia, etc.)
    /// </summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

/// <summary>
/// Item individual de resultado de Reporte de Ventas y Desempeño
/// Contiene métricas agregadas por vendedor
/// </summary>
public record ReporteVentasDesempenoItemDto(
    string? ZonificacionSponsor,        // ZONIFICACIÓN SEGÚN SPONSOR (ej: región, ciudad y agencia)
    string? IdentificacionVendedor,     // IDENTIFICACIÓN VENDEDOR (actual: cédula)
    string? NombreVendedor,             // NOMBRE VENDEDOR (actual: ejecutivo Sponsor)
    string? CargoVendedor,               // CARGO VENDEDOR (actual: cargo Ejecutivo)
    int Vendidos,                        // VENDIDOS (actual: total_vendidos) - en el rango de fechas seleccionado
    int Cobrados,                        // COBRADOS (actual: productos_cobrados) - en el rango de fechas seleccionado
    int NoCobrados,                      // NO COBRADOS (actual: productos_no_cobrados) - en el rango de fechas seleccionado
    int Anulados,                        // ANULADOS (actual: productos_anulados) - en el rango de fechas seleccionado
    int CobrosPeriodosAnteriores         // COBROS PERÍODOS ANTERIORES (actual: cobrados_meses_anteriores) - cobros históricos de meses anteriores
);

/// <summary>
/// Respuesta paginada de Reporte de Ventas y Desempeño
/// </summary>
public record ReporteVentasDesempenoConsultaResponse(
    List<ReporteVentasDesempenoItemDto> Datos,
    PaginacionDto Paginado
);

/// <summary>
/// Request para exportar Reporte de Ventas y Desempeño
/// </summary>
public record ReporteVentasDesempenoExportarRequest(
    string FechaDesde,  // Obligatorio - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
    string FechaHasta,  // Obligatorio - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
    List<string>? Productos = null,      // Filtro opcional: lista de productos
    List<string>? Planes = null,         // Filtro opcional: lista de planes
    List<string>? Sponsors = null,       // Filtro opcional: lista de sponsors
    List<string>? Vendedores = null      // Filtro opcional: lista de identificaciones de vendedores/asesores
)
{
    /// <summary>
    /// Atrapa cualquier campo adicional enviado en el JSON del request (Filtros Dinámicos)
    /// Usado para zonificación (región, ciudad, agencia, etc.)
    /// </summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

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
