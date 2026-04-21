using System.Text.Json;
using System.Text.Json.Serialization;
using Reportes.Aplicacion.Contratos;
using SaludSa.Compartido.Utilities;

namespace Reportes.Aplicacion.DTOs;

#region Base Genérica para Reportes

/// <summary>
/// Base genérica para todos los filtros de reportes que aceptan FiltrosDinamicos.
/// Reduce duplicación en la definición de filtros comunes.
/// </summary>
public abstract record ReporteFiltrosBase
{
    /// <summary>Atrapa cualquier campo adicional enviado en el JSON del request (Filtros Dinámicos).</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

/// <summary>
/// Información de paginación (reutilizable en todos los reportes)
/// </summary>
/// <param name="TotalRegistros">Total de registros disponibles</param>
/// <param name="PaginaActual">Número de página actual</param>
/// <param name="TamanoPagina">Tamaño de página utilizado</param>
/// <param name="TotalPaginas">Total de páginas disponibles</param>
public record PaginacionDto(
    int TotalRegistros,
    int PaginaActual,
    int TamanoPagina,
    int TotalPaginas
);

#endregion

#region Reporte de Ventas - DTOs

/// <summary>
/// Filtros comunes para consulta y exportación del Reporte de Ventas.
/// </summary>
public record ReporteVentasFiltrosRequest(
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Sponsors = null,
    List<string>? GrupoProducto = null,
    List<string>? Vendedores = null
) : ReporteFiltrosBase;

/// <summary>
/// Request para consultar Reporte de Ventas (solo filtros, sin paginación).
/// La paginación se maneja mediante query parameters en la URL (?pagina=1&tamanoPagina=25)
/// </summary>
public record ReporteVentasConsultaRequest(
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Sponsors = null,
    List<string>? GrupoProducto = null,
    List<string>? Vendedores = null
) : ReporteVentasFiltrosRequest(FechaHasta, FechaDesde, Productos, Planes, Sponsors, GrupoProducto, Vendedores);

/// <summary>
/// Item de resultado del reporte de Ventas.
/// </summary>
/// <param name="FechaPrimerPago">Fecha del primer pago (<c>FECHA_PRIMER_PAGO</c>) expuesta en JSON como fecha ISO 8601.</param>
/// <param name="PrimerPago">Valor textual del campo <c>PRIMER_PAGO</c> en el detalle de ventas.</param>
/// <param name="Plan">Plan tal como viene en el detalle de ventas (lake).</param>
/// <param name="NombrePlanNormalizado">Plan mostrable: si en origen es <c>PRODUCTO SIN PLAN</c>, se reemplaza por el nombre del producto.</param>
public record ReporteVentasItemDto(
    [property: ExcelColumn(Name = "SUCURSAL / AGENCIA", Order = 1)]
    string? Sucursal,

    [property: ExcelColumn(Name = "ID VENDEDOR", Order = 2)]
    string? IdentificacionVendedor,

    [property: ExcelColumn(Name = "NOMBRE VENDEDOR", Order = 3)]
    string? NombreVendedor,

    [property: ExcelColumn(Name = "ID CLIENTE", Order = 4)]
    string? IdentificacionTitular,

    [property: ExcelColumn(Name = "NOMBRE CLIENTE", Order = 5)]
    string? NombreTitular,

    [property: ExcelColumn(Name = "N° CERTIFICADO", Order = 6)]
    string? NumeroCertificado,

    [property: ExcelColumn(Name = "PRIMER PAGO", Order = 7, Hidden = true)]
    DateTime? FechaPrimerPago,

    [property: ExcelColumn(Name = "PRIMER PAGO", Order = 8)]
    string? PrimerPago,

    [property: ExcelColumn(Name = "FORMA DE PAGO", Order = 9)]
    string? FormaPago,

    [property: ExcelColumn(Name = "CUENTA", Order = 10)]
    string? TipoDeCuenta,

    [property: ExcelColumn(Name = "FECHA VENTA", Order = 11)]
    string? FechaVenta,

    [property: ExcelColumn(Name = "TIPO DE VENTA", Order = 12)]
    string? TipoVenta,

    [property: ExcelColumn(Name = "ESTADO", Order = 13)]
    string? Estado,

    [property: ExcelColumn(Name = "MONTO DE PAGO", Order = 14)]
    decimal? MontoPago,

    [property: ExcelColumn(Name = "PLAN", Order = 15)]
    string? Plan,

    [property: ExcelColumn(Name = "NOMBRE PLAN NORMALIZADO", Order = 16, Hidden = true)]
    string? NombrePlanNormalizado
);

/// <summary>
/// Respuesta paginada de Reporte de Ventas
/// </summary>
/// <param name="Datos">Lista de items del reporte de ventas</param>
/// <param name="Paginado">Información de paginación</param>
public record ReporteVentasConsultaResponse(
    List<ReporteVentasItemDto> Datos,
    PaginacionDto Paginado
);

/// <summary>
/// Request para exportar Reporte de Ventas. Mismos filtros que <see cref="ReporteVentasConsultaRequest"/>.
/// </summary>
public record ReporteVentasExportarRequest(
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Sponsors = null,
    List<string>? GrupoProducto = null,
    List<string>? Vendedores = null
) : ReporteVentasConsultaRequest(FechaHasta, FechaDesde, Productos, Planes, Sponsors, GrupoProducto, Vendedores);

#endregion

#region Reporte Total - DTOs

/// <summary>
/// Tipo de fecha para filtrado en Reporte Totales
/// </summary>
[JsonConverter(typeof(TipoFechaJsonConverter))]
public enum TipoFecha
{
    FechaVenta = 1,  // Filtra por CMP_FECHA_VENTA (HechoContrato.CmpFechaVenta)
    FechaCobro = 2   // Filtra por FECHA_PRIMER_PAGO (MetricaPago.FechaRealPrimerPago)
}

/// <summary>
/// Converter personalizado para TipoFecha que acepta números (1, 2) y strings ("venta", "cobro")
/// </summary>
public class TipoFechaJsonConverter : JsonConverter<TipoFecha>
{
    public override TipoFecha Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
        {
            var value = reader.GetInt32();
            if (Enum.IsDefined(typeof(TipoFecha), value))
            {
                return (TipoFecha)value;
            }
            throw new JsonException($"Valor numérico '{value}' no es válido para TipoFecha. Valores válidos: 1 (FechaVenta), 2 (FechaCobro)");
        }

        if (reader.TokenType == JsonTokenType.String)
        {
            var stringValue = reader.GetString();
            if (string.IsNullOrWhiteSpace(stringValue))
            {
                throw new JsonException("El valor de TipoFecha no puede estar vacío");
            }

            if (string.Equals(stringValue, "venta", StringComparison.OrdinalIgnoreCase))
            {
                return TipoFecha.FechaVenta;
            }

            if (string.Equals(stringValue, "cobro", StringComparison.OrdinalIgnoreCase))
            {
                return TipoFecha.FechaCobro;
            }

            throw new JsonException($"Valor '{stringValue}' no es válido para TipoFecha. Valores válidos: 1, 2, 'venta', 'cobro'");
        }

        throw new JsonException($"Token tipo '{reader.TokenType}' no es válido para TipoFecha. Se espera un número (1, 2) o string ('venta', 'cobro').");
    }

    public override void Write(Utf8JsonWriter writer, TipoFecha value, JsonSerializerOptions options)
    {
        writer.WriteNumberValue((int)value);
    }
}

/// <summary>
/// Tipo de fecha para filtrado
/// </summary>
/// <param name="Codigo">Código del tipo de fecha</param>
/// <param name="Nombre">Nombre descriptivo del tipo de fecha</param>
public record TipoFechaDto(
    string Codigo,
    string Nombre
);

/// <summary>
/// Filtros comunes para consulta y exportación del Reporte Total.
/// </summary>
public record ReporteTotalFiltrosRequest(
    string FechaHasta,
    TipoFecha TipoFecha,
    string? FechaDesde = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Sponsors = null,
    List<string>? GrupoProducto = null,
    List<string>? Vendedores = null
) : ReporteFiltrosBase;

/// <summary>
/// Request para consultar Reporte Total (solo filtros, sin paginación).
/// La paginación se maneja mediante query parameters en la URL (?pagina=1&tamanoPagina=25)
/// </summary>
public record ReporteTotalConsultaRequest(
    string FechaHasta,
    TipoFecha TipoFecha,
    string? FechaDesde = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Sponsors = null,
    List<string>? GrupoProducto = null,
    List<string>? Vendedores = null
) : ReporteTotalFiltrosRequest(FechaHasta, TipoFecha, FechaDesde, Productos, Planes, Sponsors, GrupoProducto, Vendedores);

/// <summary>
/// Request para exportar Reporte Total. Mismos filtros que <see cref="ReporteTotalConsultaRequest"/>.
/// </summary>
public record ReporteTotalExportarRequest(
    string FechaHasta,
    TipoFecha TipoFecha,
    string? FechaDesde = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Sponsors = null,
    List<string>? GrupoProducto = null,
    List<string>? Vendedores = null
) : ReporteTotalConsultaRequest(FechaHasta, TipoFecha, FechaDesde, Productos, Planes, Sponsors, GrupoProducto, Vendedores);

/// <summary>
/// Item de resultado del reporte Total.
/// </summary>
public class ReporteTotalItemDto
{
    [System.Text.Json.Serialization.JsonIgnore]
    public string? DescripcionJson { get; set; }

    [ExcelColumn(Hidden = true)]
    public Dictionary<string, object>? CamposDinamicos { get; set; }

    /// <summary>
    /// Identificador del cliente-plan-producto (contrato). Uso interno para deduplicación consultar/exportar.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    [ExcelColumn(Hidden = true)]
    public int? IdClientePlanProducto { get; set; }

    // Orden según CSV: TIPO IDENTIFICACIÓN,IDENTIFICACIÓN TITULAR,NOMBRE TITULAR,NÚM. CERTIFICADO,NACIONALIDAD TITULAR,FORMA DE PAGO,CAMPOS ZONIFICACIÓN DE SPONSOR,,,IDENTIFICACIÓN VENDEDOR,NOMBRE VENDEDOR,CARGO VENDEDOR,CUOTAS COBRADAS,FECHA COBERTURA DESDE,FECHA REAL PRIMER PAGO,FECHA REAL ÚLTIMO PAGO,FECHA CANCELACIÓN,ESTADO,TIPO DE VENTA,NÚM. CITAS,NÚM. QUEJAS,FECHA COBERTURA HASTA,MOTIVO CANCELACIÓN,IDENTIFICACIÓN CONTRATANTE,NOMBRE CONTRATANTE,PLAN,FECHA DIGITALIZACIÓN,VALORES DEVUELTOS,ÚLTIMA FECHA DE DEVOLUCIÓN

    // Datos Identificación - Order 0 para que aparezcan antes de columnas dinámicas
    /// <summary>
    /// Tipo de identificación del titular (cédula, pasaporte, etc.)
    /// </summary>
    [property: ExcelColumn(Name = "TIPO IDENTIFICACIÓN", Order = 0)]
    public string? TipoIdentificacion { get; set; }

    [property: ExcelColumn(Name = "IDENTIFICACIÓN TITULAR", Order = 0)]
    public string? Identificacion { get; set; }

    [property: ExcelColumn(Name = "NOMBRE TITULAR", Order = 0)]
    public string? NombresApellidos { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? Apellidos { get; set; }

    [property: ExcelColumn(Name = "NÚM. CERTIFICADO", Order = 0)]
    public string? NumeroCertificado { get; set; }

    [property: ExcelColumn(Name = "NACIONALIDAD TITULAR", Order = 0)]
    public string? Nacionalidad { get; set; }

    [property: ExcelColumn(Name = "FORMA DE PAGO", Order = 0)]
    public string? FormaPago { get; set; }

    [property: ExcelColumn(Name = "TIPO CUENTA", Order = 0)]
    public string? TipoCuenta { get; set; }

    [property: ExcelColumn(Name = "IDENTIFICACIÓN VENDEDOR", Order = 1)]
    public string? CedulaEjecutivo { get; set; }

    [property: ExcelColumn(Name = "NOMBRE VENDEDOR", Order = 2)]
    public string? EjecutivoSponsor { get; set; }

    [property: ExcelColumn(Name = "CARGO VENDEDOR", Order = 3)]
    public string? CargoEjecutivo { get; set; }

    [property: ExcelColumn(Name = "CUOTAS COBRADAS", Order = 4)]
    public long? CuotasCobradas { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public long? CuotasDevueltas { get; set; }

    [property: ExcelColumn(Name = "FECHA COBERTURA DESDE", Order = 5)]
    public string? FechaCoberturaDesde { get; set; }

    [property: ExcelColumn(Name = "FECHA REAL PRIMER PAGO", Order = 6)]
    public string? FechaRealPrimerPago { get; set; }

    [property: ExcelColumn(Name = "FECHA REAL ÚLTIMO PAGO", Order = 7)]
    public string? FechaRealUltimoPago { get; set; }

    [property: ExcelColumn(Name = "FECHA CANCELACIÓN", Order = 8)]
    public string? FechaCancelacion { get; set; }

    [property: ExcelColumn(Name = "ESTADO", Order = 9)]
    public string? Estado { get; set; }

    [property: ExcelColumn(Name = "TIPO DE VENTA", Order = 10)]
    public string? TipoVenta { get; set; }

    [property: ExcelColumn(Name = "NÚM. CITAS", Order = 11)]
    public long? Citas { get; set; }

    [property: ExcelColumn(Name = "NÚM. QUEJAS", Order = 12)]
    public long? Quejas { get; set; }

    [property: ExcelColumn(Name = "FECHA COBERTURA HASTA", Order = 13)]
    public string? FechaCoberturaHasta { get; set; }

    [property: ExcelColumn(Name = "MOTIVO CANCELACIÓN", Order = 14)]
    public string? MotivoCancelacion { get; set; }

    [property: ExcelColumn(Name = "IDENTIFICACIÓN CONTRATANTE", Order = 15)]
    public string? CedulaTitularPagador { get; set; }

    [property: ExcelColumn(Name = "NOMBRE CONTRATANTE", Order = 16)]
    public string? TitularPagador { get; set; }

    [property: ExcelColumn(Name = "GRUPO DE PRODUCTO", Order = 17)]
    public string? GrupoProducto { get; set; }

    [property: ExcelColumn(Name = "PRODUCTO", Order = 18)]
    public string? Producto { get; set; }

    [property: ExcelColumn(Name = "PLAN", Order = 19)]
    public string? PlanProducto { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? FechaActivacionPlan { get; set; }

    [property: ExcelColumn(Name = "FECHA DIGITALIZACIÓN", Order = 20)]
    public string? FechaDigitalizacion { get; set; }

    [property: ExcelColumn(Name = "VALORES DEVUELTOS", Order = 21)]
    public decimal? ValoresDevueltos { get; set; }

    [property: ExcelColumn(Name = "ÚLTIMA FECHA DE DEVOLUCIÓN", Order = 22)]
    public string? UltimaFechaDevolucion { get; set; }
}

/// <summary>
/// Respuesta paginada de Reporte Total
/// </summary>
/// <param name="Datos">Lista de items del reporte total</param>
/// <param name="Paginado">Información de paginación</param>
public record ReporteTotalConsultaResponse(
    List<ReporteTotalItemDto> Datos,
    PaginacionDto Paginado
);

#endregion

#region Reporte de Cancelaciones - DTOs

/// <summary>
/// Filtro por campo ESTADO: Consolidado (todos), Retenido (solo RETENIDO), Cancelado (todos excepto RETENIDO).
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TipoReporteCancelaciones
{
    Consolidado,
    Retenido,
    Cancelado
}

/// <summary>
/// Filtros para consulta y exportación del Reporte de Cancelaciones.
/// Se usa el mismo tipo en ambos flujos (consulta paginada y exportación) para evitar duplicación de parámetros.
/// </summary>
public record ReporteCancelacionesFiltrosRequest(
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Sponsors = null,
    List<string>? Vendedores = null,
    int? TipoCancelacion = null,
    TipoReporteCancelaciones? TipoReporte = null
) : ReporteFiltrosBase;

/// <summary>
/// Item de resultado del reporte de Cancelaciones.
/// </summary>
public class ReporteCancelacionesItemDto
{
    [property: ExcelColumn(Name = "RESPONSABLE CANCELACIÓN", Order = 0)]
    public string? ResponsableCancelacion { get; set; }

    [property: ExcelColumn(Name = "SPONSOR", Order = 0)]
    public string? Sponsor { get; set; }

    [property: ExcelColumn(Name = "GRUPO PRODUCTO", Order = 0)]
    public string? CmpNombreGrupoProducto { get; set; }

    [property: ExcelColumn(Name = "PRODUCTO", Order = 0)]
    public string? CmpProducto { get; set; }

    [property: ExcelColumn(Name = "PLAN", Order = 0)]
    public string? CmpPlanProducto { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    [ExcelColumn(Hidden = true)]
    public int? IdPlanProducto { get; set; }

    [property: ExcelColumn(Name = "NÚM. CERTIFICADO", Order = 0)]
    public string? NumeroCertificado { get; set; }

    [property: ExcelColumn(Name = "IDENTIFICACIÓN TITULAR", Order = 0)]
    public string? IdentificacionTitular { get; set; }

    [property: ExcelColumn(Name = "NOMBRE TITULAR", Order = 0)]
    public string? NombreTitular { get; set; }

    [property: ExcelColumn(Name = "FECHA VENTA", Order = 0)]
    public string? FechaVenta { get; set; }

    [property: ExcelColumn(Name = "CUOTAS COBRADAS", Order = 0)]
    public long? CuotasCobradas { get; set; }

    [property: ExcelColumn(Name = "IDENTIFICACIÓN VENDEDOR", Order = 0)]
    public string? IdentificacionVendedor { get; set; }

    [property: ExcelColumn(Name = "NOMBRE VENDEDOR", Order = 0)]
    public string? NombreVendedor { get; set; }

    /// <summary>
    /// Estado de la cancelación (origen: columna ESTADO en automáticas/retenidas o equivalente en hechos). En Excel y respuestas API va en mayúsculas.
    /// </summary>
    [property: ExcelColumn(Name = "ESTADO", Order = 1)]
    public string? Estado { get; set; }

    [property: ExcelColumn(Name = "FECHA REGISTRO", Order = 2)]
    public string? FechaRegistro { get; set; }

    [property: ExcelColumn(Name = "MOTIVO CANCELACIÓN", Order = 3)]
    public string? MotivoCancelacion { get; set; }

    [property: ExcelColumn(Name = "OBSERVACIONES", Order = 4)]
    public string? Observaciones { get; set; }

    [property: ExcelColumn(Name = "CANAL", Order = 5)]
    public string? Canal { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    [ExcelColumn(Hidden = true)]
    public string? DescripcionJson { get; set; }
}

#endregion

#region Reporte de Ventas y Desempeño - DTOs

/// <summary>
/// Respuesta con todas las opciones de filtros para Reporte de Ventas y Desempeño
/// </summary>
/// <param name="Sponsors">Lista de sponsors disponibles para filtrado</param>
/// <param name="TiposProducto">Lista de tipos de producto disponibles</param>
/// <param name="Productos">Lista de productos disponibles para filtrado</param>
/// <param name="Planes">Lista de planes disponibles para filtrado</param>
/// <param name="Zonificaciones">Lista de opciones de zonificación disponibles para filtrado (dinámica por sponsor)</param>
public record ReporteVentasDesempenoFiltrosDto(
    List<SponsorFiltroDto> Sponsors,
    List<TipoProductoFiltroDto> TiposProducto,
    List<ProductoFiltroDto> Productos,
    List<PlanFiltroDto> Planes,
    List<ZonificacionFiltroDto> Zonificaciones
);

/// <summary>
/// Filtros comunes para consulta y exportación del Reporte de Ventas y Desempeño.
/// Zonificación dinámica: region, zona, agencia, provincia, ciudad, etc. se envían en FiltrosDinamicos según el sponsor.
/// </summary>
public record ReporteVentasDesempenoFiltrosRequest(
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Sponsors = null,
    List<string>? Vendedores = null,
    List<string>? GruposProducto = null,
    List<string>? Zonificaciones = null,
    [property: System.Text.Json.Serialization.JsonPropertyName("seleccionadoTodos")]
    List<string>? SeleccionadoTodos = null
) : ReporteFiltrosBase;

/// <summary>
/// Request para consultar Reporte de Ventas y Desempeño (solo filtros, sin paginación)
/// La paginación se maneja mediante query parameters en la URL (?pagina=1&tamanoPagina=25)
/// </summary>
public record ReporteVentasDesempenoConsultaRequest(
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Sponsors = null,
    List<string>? Vendedores = null,
    List<string>? GruposProducto = null,
    List<string>? Zonificaciones = null,
    List<string>? SeleccionadoTodos = null
) : ReporteVentasDesempenoFiltrosRequest(FechaHasta, FechaDesde, Productos, Planes, Sponsors, Vendedores, GruposProducto, Zonificaciones, SeleccionadoTodos);

/// <summary>
/// Item de resultado del reporte de Ventas y Desempeño.
/// </summary>
public class ReporteVentasDesempenoItemDto
{
    [System.Text.Json.Serialization.JsonIgnore]
    public string? DescripcionJson { get; set; }

    [ExcelColumn(Hidden = true)]
    public Dictionary<string, object>? CamposDinamicos { get; set; }

    [property: ExcelColumn(Name = "IDENTIFICACIÓN VENDEDOR", Order = 1)]
    public string? IdentificacionVendedor { get; set; }

    [property: ExcelColumn(Name = "NOMBRE VENDEDOR", Order = 2)]
    public string? NombreVendedor { get; set; }

    [property: ExcelColumn(Name = "PERFIL", Order = 3)]
    public string? CargoVendedor { get; set; }

    [property: ExcelColumn(Name = "VENDIDOS", Order = 4)]
    public int Vendidos { get; set; }

    [property: ExcelColumn(Name = "COBRADOS", Order = 5)]
    public int Cobrados { get; set; }

    [property: ExcelColumn(Name = "NO COBRADOS", Order = 6)]
    public int NoCobrados { get; set; }

    [property: ExcelColumn(Name = "ANULADOS", Order = 7)]
    public int Anulados { get; set; }

    [property: ExcelColumn(Name = "COBROS PER. ANT.", Order = 8)]
    public int CobrosPeriodosAnteriores { get; set; }
}

/// <summary>
/// Respuesta paginada de Reporte de Ventas y Desempeño
/// </summary>
/// <param name="Datos">Lista de items del reporte de ventas y desempeño</param>
/// <param name="Paginado">Información de paginación</param>
public record ReporteVentasDesempenoConsultaResponse(
    List<ReporteVentasDesempenoItemDto> Datos,
    PaginacionDto Paginado
);

/// <summary>
/// Request para exportar Reporte de Ventas y Desempeño
/// </summary>
public record ReporteVentasDesempenoExportarRequest(
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Sponsors = null,
    List<string>? Vendedores = null,
    List<string>? GruposProducto = null,
    List<string>? Zonificaciones = null,
    List<string>? SeleccionadoTodos = null
) : ReporteVentasDesempenoFiltrosRequest(FechaHasta, FechaDesde, Productos, Planes, Sponsors, Vendedores, GruposProducto, Zonificaciones, SeleccionadoTodos);

#endregion

#region Reporte de Cuotas Cobradas - DTOs

/// <summary>
/// DTO para opciones de Grupo de Producto
/// </summary>
/// <param name="Id">Identificador único del grupo de producto</param>
/// <param name="Codigo">Código del grupo de producto</param>
/// <param name="Nombre">Nombre del grupo de producto</param>
/// <param name="SponsorId">Identificador del sponsor al que pertenece</param>
public record GrupoProductoFiltroDto(
    string Id,
    string Codigo,
    string Nombre,
    string SponsorId
);

/// <summary>
/// DTO para zonificación dinámica por sponsor
/// </summary>
/// <param name="Id">Identificador único de la zonificación</param>
/// <param name="Codigo">Código de la zonificación</param>
/// <param name="Nombre">Nombre de la zonificación</param>
/// <param name="Nivel">Nivel de la zonificación (región, zona, agencia, etc.)</param>
/// <param name="PadreId">Identificador del elemento padre en la estructura de zonificación (opcional)</param>
/// <param name="SponsorId">Identificador del sponsor al que pertenece</param>
public record ZonificacionFiltroDto(
    string Id,
    string Codigo,
    string Nombre,
    string Nivel,
    string? PadreId,
    string SponsorId
);

/// <summary>
/// Respuesta con todas las opciones de filtros para Reporte de Cuotas Cobradas
/// </summary>
/// <param name="Sponsors">Lista de sponsors disponibles para filtrado</param>
/// <param name="GruposProducto">Lista de grupos de producto disponibles para filtrado</param>
/// <param name="Productos">Lista de productos disponibles para filtrado</param>
/// <param name="Planes">Lista de planes disponibles para filtrado</param>
/// <param name="Zonificaciones">Lista de opciones de zonificación disponibles para filtrado</param>
public record ReporteCuotasCobradasFiltrosDto(
    List<SponsorFiltroDto> Sponsors,
    List<GrupoProductoFiltroDto> GruposProducto,
    List<ProductoFiltroDto> Productos,
    List<PlanFiltroDto> Planes,
    List<ZonificacionFiltroDto> Zonificaciones
);

/// <summary>
/// Filtros comunes para consulta y exportación del Reporte de Cuotas Cobradas.
/// </summary>
public record ReporteCuotasCobradasFiltrosRequest(
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Zonificaciones = null,
    [property: System.Text.Json.Serialization.JsonPropertyName("seleccionadoTodos")]
    List<string>? SeleccionadoTodos = null
) : ReporteFiltrosBase;

/// <summary>
/// Request para consultar Reporte de Cuotas Cobradas
/// </summary>
public record ReporteCuotasCobradasConsultaRequest(
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Zonificaciones = null,
    List<string>? SeleccionadoTodos = null
) : ReporteCuotasCobradasFiltrosRequest(FechaHasta, FechaDesde, Sponsors, GruposProducto, Productos, Planes, Zonificaciones, SeleccionadoTodos);

/// <summary>
/// Item de resultado del reporte de Cuotas Cobradas.
/// </summary>
public class ReporteCuotasCobradasItemDto
{
    [System.Text.Json.Serialization.JsonIgnore]
    [ExcelColumn(Hidden = true)]
    public string? DescripcionJson { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    [ExcelColumn(Hidden = true)]
    public string? ZonificacionSponsor { get; set; }

    [property: ExcelColumn(Name = "FECHA VENTA", Order = 0)]
    public string? FechaVenta { get; set; }

    [property: ExcelColumn(Name = "IDENTIFICACIÓN TITULAR", Order = 0)]
    public string? IdentificacionTitular { get; set; }

    [property: ExcelColumn(Name = "NOMBRE TITULAR", Order = 0)]
    public string? NombreTitular { get; set; }

    [property: ExcelColumn(Name = "ID VENDEDOR", Order = 1)]
    public string? IdentificacionVendedor { get; set; }

    [property: ExcelColumn(Name = "NOMBRE VENDEDOR", Order = 2)]
    public string? NombreVendedor { get; set; }

    [property: ExcelColumn(Name = "CUOTAS COBRADAS", Order = 3)]
    public long? CuotasCobradas { get; set; }

    /// <summary>Oculta en Excel: la columna visible &quot;FECHA DESDE&quot; usa <see cref="FechaPrimerPago"/>.</summary>
    [property: ExcelColumn(Hidden = true)]
    public string? FechaCoberturaDesde { get; set; }

    [property: ExcelColumn(Name = "FECHA REAL ÚLTIMO PAGO", Order = 5)]
    public string? FechaRealUltimoPago { get; set; }

    [property: ExcelColumn(Name = "ESTADO", Order = 6)]
    public string? Estado { get; set; }

    [property: ExcelColumn(Name = "MOTIVO CANCELACIÓN", Order = 7)]
    public string? MotivoCancelacion { get; set; }

    [property: ExcelColumn(Name = "IDENTIFICACIÓN CONTRATANTE", Order = 8)]
    public string? IdentificacionContratante { get; set; }

    [property: ExcelColumn(Name = "NOMBRE CONTRATANTE", Order = 9)]
    public string? NombreContratante { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? FechaCoberturaHasta { get; set; }

    /// <summary>En Excel se exporta con el encabezado FECHA DESDE (misma columna que antes mostraba cobertura desde).</summary>
    [property: ExcelColumn(Name = "FECHA DESDE", Order = 4)]
    public string? FechaPrimerPago { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public long? NumCitas { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? Producto { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? Plan { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? GrupoProducto { get; set; }

    [JsonExtensionData]
    [ExcelColumn(Hidden = true)]
    public Dictionary<string, object>? CamposDinamicos { get; set; }
}

/// <summary>
/// Respuesta paginada de Reporte de Cuotas Cobradas
/// </summary>
/// <param name="Datos">Lista de items del reporte de cuotas cobradas</param>
/// <param name="Paginado">Información de paginación</param>
public record ReporteCuotasCobradasConsultaResponse(
    List<ReporteCuotasCobradasItemDto> Datos,
    PaginacionDto Paginado
);

/// <summary>
/// Request para exportar Reporte de Cuotas Cobradas
/// </summary>
public record ReporteCuotasCobradasExportarRequest(
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Zonificaciones = null,
    List<string>? SeleccionadoTodos = null
) : ReporteCuotasCobradasFiltrosRequest(FechaHasta, FechaDesde, Sponsors, GruposProducto, Productos, Planes, Zonificaciones, SeleccionadoTodos);

/// <summary>
/// Metadatos del reporte para el encabezado del archivo Excel
/// </summary>
/// <param name="NombreSponsor">Nombre del sponsor para el cual se generó el reporte</param>
/// <param name="Usuario">Usuario que generó el reporte</param>
/// <param name="FechaConsulta">Fecha en que se realizó la consulta</param>
/// <param name="NumeroSecuencial">Número secuencial del reporte</param>
/// <param name="PeriodoSeleccionado">Periodo seleccionado para el reporte</param>
/// <param name="GruposProducto">Grupos de producto filtrados (opcional)</param>
/// <param name="Productos">Productos filtrados (opcional)</param>
/// <param name="Planes">Planes filtrados (opcional)</param>
/// <param name="Zonificacion">Zonificación filtrada (opcional)</param>
public record ReporteCuotasCobradasMetadataDto(
    string NombreSponsor,
    string Usuario,
    DateTime FechaConsulta,
    int NumeroSecuencial,
    string PeriodoSeleccionado,
    string? GruposProducto,
    string? Productos,
    string? Planes,
    string? Zonificacion
);

#endregion

#region DTOs para Reporte de Detalle de Pagos

/// <summary>
/// Filtros del Reporte de Detalle de Pagos para consulta (paginada o completa), totales y exportación.
/// Un solo contrato evita duplicar la misma lista de parámetros en tipos distintos.
/// </summary>
/// <param name="FechaHasta">Fecha hasta (obligatoria). Filtro por CMP_FECHA_PAGADA (tabla liquidación detalle pago producto).</param>
/// <param name="FechaDesde">Fecha desde (opcional). Si no se envía, no se aplica filtro desde.</param>
/// <param name="TipoReporte">Código del tipo de reporte: DETALLE_PAGOS_GRUPALES o DETALLE_PAGO_POR_PRODUCTO.</param>
/// <param name="Sponsors">Lista de IDs de sponsor para filtrar.</param>
/// <param name="Perfiles">Lista de IDs de perfil (opcional).</param>
/// <param name="NombreUsuario">Lista de nombres/IDs de usuario (opcional).</param>
/// <param name="SeleccionadoTodos">Indicadores de "seleccionar todos" (opcional).</param>
/// <param name="Zona">Lista de IDs de zona para filtro por zonificación (ID_JSON).</param>
/// <param name="Sucursal">Lista de IDs de sucursal para filtro por zonificación (ID_JSON).</param>
/// <param name="Agencia">Lista de IDs de agencia para filtro por zonificación (ID_JSON).</param>
/// <param name="GruposProducto">Lista de IDs de grupo de producto (opcional). El front puede enviar "grupoProducto".</param>
/// <param name="Productos">Lista de IDs o nombres de producto para filtrar (igual que Cuotas Cobradas / Siniestros).</param>
/// <param name="Planes">Lista de IDs o nombres de plan para filtrar (igual que Cuotas Cobradas / Siniestros).</param>
public record ReporteDetallePagosFiltrosRequest(
    string FechaHasta,
    string? FechaDesde = null,
    string? TipoReporte = null,
    List<string>? Sponsors = null,
    List<string>? Perfiles = null,
    List<string>? NombreUsuario = null,
    List<string>? SeleccionadoTodos = null,
    List<string>? Zona = null,
    List<string>? Sucursal = null,
    List<string>? Agencia = null,
    [property: JsonPropertyName("grupoProducto")] List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null
) : ReporteFiltrosBase;

/// <summary>
/// Request para consultar el Reporte de Detalle de Pagos.
/// Acepta filtros estándar (sponsors, zona, sucursal, agencia) y un solo tipo de reporte por consulta.
/// </summary>
public record ReporteDetallePagosConsultaRequest(
    string FechaHasta,
    string? FechaDesde = null,
    string? TipoReporte = null,
    List<string>? Sponsors = null,
    List<string>? Perfiles = null,
    List<string>? NombreUsuario = null,
    List<string>? SeleccionadoTodos = null,
    List<string>? Zona = null,
    List<string>? Sucursal = null,
    List<string>? Agencia = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null
) : ReporteDetallePagosFiltrosRequest(FechaHasta, FechaDesde, TipoReporte, Sponsors, Perfiles, NombreUsuario, SeleccionadoTodos, Zona, Sucursal, Agencia, GruposProducto, Productos, Planes);

/// <summary>
/// Request para exportar el Reporte de Detalle de Pagos.
/// Mismos filtros estándar que la consulta.
/// </summary>
public record ReporteDetallePagosExportarRequest(
    string FechaHasta,
    string? FechaDesde = null,
    string? TipoReporte = null,
    List<string>? Sponsors = null,
    List<string>? Perfiles = null,
    List<string>? NombreUsuario = null,
    List<string>? SeleccionadoTodos = null,
    List<string>? Zona = null,
    List<string>? Sucursal = null,
    List<string>? Agencia = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null
) : ReporteDetallePagosFiltrosRequest(FechaHasta, FechaDesde, TipoReporte, Sponsors, Perfiles, NombreUsuario, SeleccionadoTodos, Zona, Sucursal, Agencia, GruposProducto, Productos, Planes);

/// <summary>
/// Item de opción "Tipo de Reporte" para el Reporte de Detalle de Pagos (origen: catálogo TIPO_REPORTE_DETALLE_PAGOS).
/// </summary>
public record TipoReporteDetallePagosItemDto(
    Guid IdCatalogoDetalles,
    string Codigo,
    string Valor,
    int Orden
);

/// <summary>
/// Filtros disponibles para el Reporte de Detalle de Pagos (incluye opciones del catálogo Tipo de Reporte).
/// </summary>
public record ReporteDetallePagosFiltrosDto(
    List<TipoReporteDetallePagosItemDto> TiposReporte
);

/// <summary>
/// Fila del reporte Detalle de Pagos Grupales (agregado por producto/plan + fila TOTAL), equivalente al UNION del script sobre sl_rp_detalle_pagos_por_producto.
/// </summary>
public class ReporteDetallePagosGrupalesItemDto
{
    /// <summary>Nombre del producto o la constante TOTAL en la fila de totales.</summary>
    [property: ExcelColumn(Name = "PRODUCTO", Order = 1)]
    public string? Producto { get; set; }

    /// <summary>Plan o cadena vacía en la fila TOTAL.</summary>
    [property: ExcelColumn(Name = "PLAN", Order = 2)]
    public string? PlanProducto { get; set; }

    /// <summary>Cantidad de titulares (COUNT de identificación) o total de filas en la fila TOTAL.</summary>
    [property: ExcelColumn(Name = "TOTAL TITULARES", Order = 3)]
    public int TotalTitulares { get; set; }

    /// <summary>Máximo de total tarifa por grupo; nulo en la fila TOTAL.</summary>
    [property: ExcelColumn(Name = "PRIMA TOTAL POR CLIENTE", Order = 4)]
    public decimal? PrimaTotal { get; set; }

    /// <summary>Total calculado (titulares × prima máxima) o total global en la fila TOTAL.</summary>
    [property: ExcelColumn(Name = "TOTAL", Order = 5)]
    public decimal? Total { get; set; }

    /// <summary>1 = filas agrupadas; 2 = fila TOTAL.</summary>
    [property: ExcelColumn(Name = "ORDEN", Order = 6, Hidden = true)]
    public int Orden { get; set; }
}

/// <summary>
/// Fila de detalle por titular para la segunda hoja del Excel de Detalle de Pagos Grupales (origen: sl_rp_detalle_pagos_por_producto).
/// Mismos criterios de filtro que el resumen, orden por identificación.
/// </summary>
public class ReporteDetallePagosGrupalesDetalleFilaDto
{
    /// <summary>Nombre del producto.</summary>
    [property: ExcelColumn(Name = "PRODUCTO", Order = 1)]
    public string? Producto { get; set; }

    /// <summary>Plan del producto.</summary>
    [property: ExcelColumn(Name = "PLAN", Order = 2)]
    public string? PlanProducto { get; set; }

    /// <summary>Identificación del titular.</summary>
    [property: ExcelColumn(Name = "IDENTIFICACIÓN TITULAR", Order = 3)]
    public string? Identificacion { get; set; }

    /// <summary>Nombre completo del titular.</summary>
    [property: ExcelColumn(Name = "NOMBRES TITULAR", Order = 4)]
    public string? NombreCompleto { get; set; }

    /// <summary>Total tarifa.</summary>
    [property: ExcelColumn(Name = "PRIMA TOTAL POR CLIENTE", Order = 5)]
    public decimal? TotalTarifa { get; set; }
}

/// <summary>
/// Item individual del Reporte de Detalle de Pagos (tabla sl_rp_liquidacion_detalle_pago_producto).
/// La exportación a Excel incluye solo columnas marcadas con nombre y orden; el resto va con <c>Hidden</c>.
/// </summary>
public class ReporteDetallePagosItemDto
{
    [property: ExcelColumn(Hidden = true)]
    public int? IdPagoCuota { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public int? IdClientePlanProducto { get; set; }

    [property: ExcelColumn(Name = "N° PÓLIZA", Order = 1)]
    public string? NumeroPoliza { get; set; }

    [property: ExcelColumn(Name = "N° CERTIFICADO", Order = 2)]
    public string? NumeroCertificado { get; set; }

    [property: ExcelColumn(Name = "TIPO IDENTIFICACIÓN", Order = 3)]
    public string? TipoIdentificacion { get; set; }

    [property: ExcelColumn(Name = "NÚMERO IDENTIFICACIÓN", Order = 4)]
    public string? NumeroIdentificacion { get; set; }

    [property: ExcelColumn(Name = "NOMBRE TITULAR", Order = 5)]
    public string? NombresTitular { get; set; }

    [property: ExcelColumn(Name = "TIPO DE CUENTA", Order = 6)]
    public string? TipoCuenta { get; set; }

    [property: ExcelColumn(Name = "FECHA EFECTIVA DE PAGO", Order = 7)]
    public string? FechaEfectivaPago { get; set; }

    [property: ExcelColumn(Name = "PRIMA TOTAL", Order = 8)]
    public decimal? PrimaTotal { get; set; }

    [property: ExcelColumn(Name = "IMPUESTO RETENIDO", Order = 9)]
    public decimal? ImpuestoRetenido { get; set; }

    [property: ExcelColumn(Name = "PRIMA SIN RETENCIÓN", Order = 10)]
    public decimal? PrimaNeta { get; set; }

    [property: ExcelColumn(Name = "COBRO TARJETA", Order = 11)]
    public decimal? CobroTarjeta { get; set; }

    [property: ExcelColumn(Name = "GRUPO PRODUCTO", Order = 12)]
    public string? GrupoProducto { get; set; }

    [property: ExcelColumn(Name = "PRODUCTO", Order = 13)]
    public string? Producto { get; set; }

    [property: ExcelColumn(Name = "PLAN", Order = 14)]
    public string? Plan { get; set; }

    /// <summary>Nombre del sponsor en origen; en Excel se exporta como columna "Contratante".</summary>
    [property: ExcelColumn(Name = "CONTRATANTE", Order = 15)]
    public string? Sponsor { get; set; }

    [property: ExcelColumn(Name = "FECHA COBERTURA DESDE", Order = 16)]
    public string? FechaCobertura { get; set; }

    [property: ExcelColumn(Name = "FECHA REAL DEL PRIMER PAGO", Order = 17)]
    public string? FechaRealPrimerPago { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? FechaAPagar { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public int? Periodo { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public int? AnioPago { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public int? MesPago { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public int? IdPlanProducto { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public int? IdProducto { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public short? IdSponsor { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? IdJson { get; set; }

    /// <summary>DESCRIPCION_JSON en Fabric (liquidación detalle pago producto).</summary>
    [property: ExcelColumn(Hidden = true)]
    public string? DescripcionJson { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? FechaAnioMes { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? FechaCarga { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? Sponsor2 { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public short? IdSucursal { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? FechaProceso { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public short? IdGrupoProducto { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public short? IdEstadoDePago { get; set; }
}

/// <summary>
/// Totales numéricos agregados del Reporte de Detalle de Pagos (repositorio, Excel).
/// Origen: sl_rp_liquidacion_detalle_pago_producto.
/// </summary>
public class ReporteDetallePagosTotalesAgregadosDto
{
    public int TotalRegistros { get; set; }
    public int TotalCobrosPeriodoCantidad { get; set; }
    public decimal TotalCobrosPeriodoValor { get; set; }
    public int TotalCobrosCuentasCantidad { get; set; }
    public decimal TotalCobrosCuentasValor { get; set; }
    public int TotalCobrosTarjetasCantidad { get; set; }
    public decimal TotalCobrosTarjetasValor { get; set; }
    /// <summary>
    /// Cantidad de filas cobrado + tarjeta con retención no nula y distinta de 0.
    /// </summary>
    public int TotalImpuestosCantidad { get; set; }
    /// <summary>
    /// Equivale a TOT_IMP_VAL: suma de ROUND(CMP_VALOR_RETENCION, 2) por fila (estado cobrado, medio tarjeta).
    /// </summary>
    public decimal TotalImpuestosValor { get; set; }
    /// <summary>
    /// Equivale a PRIM_TAR_TOT_VAL: TOT_TARJ_VAL − TOT_IMP_VAL.
    /// </summary>
    public decimal PrimaTotalTarjetasValor { get; set; }
    public int TotalDevolucionesCantidad { get; set; }
    public decimal TotalDevolucionesValor { get; set; }
}

/// <summary>
/// Totales del Reporte de Detalle de Pagos para la API JSON (mismos nombres de propiedad; valores como texto con miles y decimales, cultura es-EC).
/// </summary>
public class ReporteDetallePagosTotalesDto
{
    /// <summary>
    /// Inicio del período consultado (solo fecha, formato ISO yyyy-MM-dd). Null si no se envió FechaDesde.
    /// </summary>
    public string? FechaDesde { get; set; }

    /// <summary>
    /// Fin del período consultado (solo fecha, formato ISO yyyy-MM-dd), alineado al día calendario del filtro FechaHasta.
    /// </summary>
    public string FechaHasta { get; set; } = string.Empty;

    /// <summary>Total de registros con separador de miles (N0, es-EC).</summary>
    public string TotalRegistros { get; set; } = string.Empty;

    /// <summary>Cantidad con separador de miles (N0, es-EC).</summary>
    public string TotalCobrosPeriodoCantidad { get; set; } = string.Empty;

    /// <summary>Valor con miles y dos decimales (N2, es-EC).</summary>
    public string TotalCobrosPeriodoValor { get; set; } = string.Empty;

    /// <summary>Cantidad con separador de miles (N0, es-EC).</summary>
    public string TotalCobrosCuentasCantidad { get; set; } = string.Empty;

    /// <summary>Valor con miles y dos decimales (N2, es-EC).</summary>
    public string TotalCobrosCuentasValor { get; set; } = string.Empty;

    /// <summary>Cantidad con separador de miles (N0, es-EC).</summary>
    public string TotalCobrosTarjetasCantidad { get; set; } = string.Empty;

    /// <summary>Valor con miles y dos decimales (N2, es-EC).</summary>
    public string TotalCobrosTarjetasValor { get; set; } = string.Empty;

    /// <summary>Cantidad con separador de miles (N0, es-EC).</summary>
    public string TotalImpuestosCantidad { get; set; } = string.Empty;

    /// <summary>Valor con miles y dos decimales (N2, es-EC).</summary>
    public string TotalImpuestosValor { get; set; } = string.Empty;

    /// <summary>Valor con miles y dos decimales (N2, es-EC).</summary>
    public string PrimaTotalTarjetasValor { get; set; } = string.Empty;

    /// <summary>Cantidad con separador de miles (N0, es-EC).</summary>
    public string TotalDevolucionesCantidad { get; set; } = string.Empty;

    /// <summary>Valor con miles y dos decimales (N2, es-EC).</summary>
    public string TotalDevolucionesValor { get; set; } = string.Empty;
}

/// <summary>
/// Respuesta paginada del Reporte de Detalle de Pagos.
/// </summary>
public record ReporteDetallePagosConsultaResponse(
    List<ReporteDetallePagosItemDto> Datos,
    PaginacionDto Paginado
);

#endregion

#region DTOs para Reporte de Alertas

/// <summary>
/// Filtros disponibles para el Reporte de Alertas (compartidos entre sub-reportes)
/// </summary>
/// <param name="Sponsors">Lista de sponsors disponibles para filtrado</param>
/// <param name="GruposProducto">Lista de grupos de producto disponibles para filtrado</param>
/// <param name="Productos">Lista de productos disponibles para filtrado</param>
/// <param name="Planes">Lista de planes disponibles para filtrado</param>
/// <param name="Vendedores">Lista de vendedores disponibles para filtrado</param>
public record ReporteAlertasFiltrosDto(
    List<SponsorFiltroDto> Sponsors,
    List<TipoProductoFiltroDto> GruposProducto,
    List<ProductoFiltroDto> Productos,
    List<PlanFiltroDto> Planes,
    List<VendedorFiltroDto> Vendedores
);

/// <summary>
/// Filtros comunes para consulta y exportación unificada de reportes de alertas.
/// </summary>
public record ReporteAlertasFiltrosUnificadoRequest(
    TipoReporteAlertas TipoReporte,
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Vendedores = null
) : ReporteFiltrosBase;

/// <summary>
/// Request unificado para consultar cualquier tipo de reporte de alertas.
/// El tipo de reporte se especifica mediante el campo TipoReporte
/// </summary>
public record ReporteAlertasConsultaUnificadoRequest(
    TipoReporteAlertas TipoReporte,
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Vendedores = null
) : ReporteAlertasFiltrosUnificadoRequest(TipoReporte, FechaHasta, FechaDesde, Sponsors, GruposProducto, Productos, Planes, Vendedores);

/// <summary>
/// Request unificado para exportar cualquier tipo de reporte de alertas.
/// El tipo de reporte se especifica mediante el campo TipoReporte
/// </summary>
public record ReporteAlertasExportarUnificadoRequest(
    TipoReporteAlertas TipoReporte,
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Vendedores = null
) : ReporteAlertasFiltrosUnificadoRequest(TipoReporte, FechaHasta, FechaDesde, Sponsors, GruposProducto, Productos, Planes, Vendedores);

/// <summary>
/// Request para exportar reporte de alertas con tipo de reporte incluido
/// </summary>
public record ExportarReporteAlertasUnificadoRequest(
    [property: System.Text.Json.Serialization.JsonPropertyName("tipoReporte")]
    TipoReporteAlertas TipoReporte,
    [property: System.Text.Json.Serialization.JsonPropertyName("tipoExportacion")]
    [property: System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter))]
    ExportType TipoExportacion,
    [property: System.Text.Json.Serialization.JsonPropertyName("nombreReporte")]
    string NombreReporte,
    [property: System.Text.Json.Serialization.JsonPropertyName("nombreArchivo")]
    string NombreArchivo,
    [property: System.Text.Json.Serialization.JsonPropertyName("filtros")]
    ReporteAlertasExportarUnificadoRequest Filtros,
    [property: System.Text.Json.Serialization.JsonPropertyName("sponsorId")]
    string? SponsorId = null,
    [property: System.Text.Json.Serialization.JsonPropertyName("columnMappings")]
    Dictionary<string, string>? ColumnMappings = null
);

#region Base para Sub-reportes de Alertas (con Zonificación)

/// <summary>
/// Filtros base compartidos por sub-reportes de Alertas que incluyen zonificación.
/// Reduce duplicación entre Re-ventas, Cancelaciones Cuota 0 y 1, y Devoluciones.
/// </summary>
public record ReporteAlertasFiltrosRequestBase(
    TipoReporteAlertas TipoReporte,
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null
) : ReporteFiltrosBase;

/// <summary>
/// Base común para ítems de sub-reportes de Alertas con zonificación.
/// Reduce duplicación entre Re-ventas, Cancelaciones Cuota 0 y 1, y Devoluciones.
/// Los campos de zonificación se agregan dinámicamente desde DESCRIPCION_JSON.
/// </summary>
public abstract class ReporteAlertasItemDtoBaseZonificacion
{
    [ExcelColumn(Hidden = true)]
    public string? ZonificacionSponsor { get; set; }

    public string? GrupoProducto { get; set; }
    public string? Producto { get; set; }
    public string? Plan { get; set; }
    public string? IdentificacionTitular { get; set; }
    public string? NombreTitular { get; set; }
    public string? DireccionInmueble { get; set; }
    public string? FechaVenta { get; set; }
    public string? FechaCancelacion { get; set; }
    public int CuotasCobradas { get; set; }
    public string? IdentificacionVendedor { get; set; }
    public string? NombreVendedor { get; set; }

    [ExcelColumn(Name = "SUCURSAL", Order = 0)]
    public string? Sucursal { get; set; }

    public string? Estado { get; set; }

    [JsonExtensionData]
    [ExcelColumn(Hidden = true)]
    public Dictionary<string, object>? CamposDinamicos { get; set; }
}

#endregion

#region Sub-reporte: Re-ventas

/// <summary>
/// Filtros comunes para consulta y exportación del sub-reporte de Re-ventas.
/// </summary>
public record ReporteAlertasReventasFiltrosRequest(
    TipoReporteAlertas TipoReporte,
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null
) : ReporteAlertasFiltrosRequestBase(TipoReporte, FechaHasta, FechaDesde, Sponsors, GruposProducto, Productos, Planes);

/// <summary>
/// Request para consultar el sub-reporte de Re-ventas
/// El tipo de reporte se especifica mediante el campo tipoReporte usando los códigos del catálogo.
/// Códigos válidos: "REVENTAS" o nombres descriptivos como "Re-ventas"
/// </summary>
public record ReporteAlertasReventasConsultaRequest(
    TipoReporteAlertas TipoReporte,
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null
) : ReporteAlertasReventasFiltrosRequest(TipoReporte, FechaHasta, FechaDesde, Sponsors, GruposProducto, Productos, Planes);

/// <summary>
/// Item del sub-reporte de Re-ventas.
/// </summary>
public class ReporteAlertasReventasItemDto : ReporteAlertasItemDtoBaseZonificacion
{
}

/// <summary>
/// Request para exportar el sub-reporte de Re-ventas
/// El tipo de reporte se especifica mediante el campo tipoReporte usando los códigos del catálogo.
/// Códigos válidos: "REVENTAS" o nombres descriptivos como "Re-ventas"
/// </summary>
public record ReporteAlertasReventasExportarRequest(
    TipoReporteAlertas TipoReporte,
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null
) : ReporteAlertasReventasFiltrosRequest(TipoReporte, FechaHasta, FechaDesde, Sponsors, GruposProducto, Productos, Planes);

#endregion

#region Sub-reporte: Cancelaciones Cuota 0 y 1

/// <summary>
/// Filtros comunes para consulta y exportación del sub-reporte de Cancelaciones Cuota 0 y 1.
/// </summary>
public record ReporteAlertasCancelacionesCuota01FiltrosRequest(
    TipoReporteAlertas TipoReporte,
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null
) : ReporteAlertasFiltrosRequestBase(TipoReporte, FechaHasta, FechaDesde, Sponsors, GruposProducto, Productos, Planes);

/// <summary>
/// Request para consultar el sub-reporte de Cancelaciones Cuota 0 y 1
/// </summary>
public record ReporteAlertasCancelacionesCuota01ConsultaRequest(
    TipoReporteAlertas TipoReporte,
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null
) : ReporteAlertasCancelacionesCuota01FiltrosRequest(TipoReporte, FechaHasta, FechaDesde, Sponsors, GruposProducto, Productos, Planes);

/// <summary>
/// Item del sub-reporte de Cancelaciones Cuota 0 y 1.
/// </summary>
public class ReporteAlertasCancelacionesCuota01ItemDto : ReporteAlertasItemDtoBaseZonificacion
{
}

/// <summary>
/// Request para exportar el sub-reporte de Cancelaciones Cuota 0 y 1
/// </summary>
public record ReporteAlertasCancelacionesCuota01ExportarRequest(
    TipoReporteAlertas TipoReporte,
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null
) : ReporteAlertasCancelacionesCuota01FiltrosRequest(TipoReporte, FechaHasta, FechaDesde, Sponsors, GruposProducto, Productos, Planes);

#endregion

#region Sub-reporte: Cancelaciones por Vendedor

/// <summary>
/// Filtros comunes para consulta y exportación del sub-reporte de Cancelaciones por Vendedor.
/// </summary>
public record ReporteAlertasCancelacionesVendedorFiltrosRequest(
    TipoReporteAlertas TipoReporte,
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Vendedores = null
) : ReporteFiltrosBase;

/// <summary>
/// Request para consultar el sub-reporte de Cancelaciones por Vendedor
/// </summary>
public record ReporteAlertasCancelacionesVendedorConsultaRequest(
    TipoReporteAlertas TipoReporte,
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Vendedores = null
) : ReporteAlertasCancelacionesVendedorFiltrosRequest(TipoReporte, FechaHasta, FechaDesde, Sponsors, GruposProducto, Productos, Planes, Vendedores);

/// <summary>
/// Item del sub-reporte de Cancelaciones por Vendedor.
/// Los campos de zonificación se agregan dinámicamente desde DESCRIPCION_JSON.
/// </summary>
public class ReporteAlertasCancelacionesVendedorItemDto
{
    [ExcelColumn(Hidden = true)]
    public string? ZonificacionSponsor { get; set; }

    public string? GrupoProducto { get; set; }
    public string? Producto { get; set; }
    public string? Plan { get; set; }
    public string? IdentificacionVendedor { get; set; }
    public string? NombreVendedor { get; set; }
    public string? Sucursal { get; set; }
    public int NumVentas { get; set; }

    [ExcelColumn(Name = "NÚM. CANCELACIONES CON 0 A 2 CUOTAS PAGADAS")]
    public int CancelacionesCuota02 { get; set; }

    [ExcelColumn(Name = "% CANCELACIONES CON 0 A 2 CUOTAS PAGADAS")]
    public decimal PorcentajeCancelacionesCuota02 { get; set; }

    [ExcelColumn(Name = "NÚM. CANCELACIONES CON 3 O MÁS CUOTAS PAGADAS")]
    public int CancelacionesCuota3Mas { get; set; }

    [ExcelColumn(Name = "% CANCELACIONES CON 3 O MÁS CUOTAS PAGADAS")]
    public decimal PorcentajeCancelacionesCuota3Mas { get; set; }

    [JsonExtensionData]
    [ExcelColumn(Hidden = true)]
    public Dictionary<string, object>? CamposDinamicos { get; set; }
}

/// <summary>
/// Request para exportar el sub-reporte de Cancelaciones por Vendedor
/// </summary>
public record ReporteAlertasCancelacionesVendedorExportarRequest(
    TipoReporteAlertas TipoReporte,
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Vendedores = null
) : ReporteAlertasCancelacionesVendedorFiltrosRequest(TipoReporte, FechaHasta, FechaDesde, Sponsors, GruposProducto, Productos, Planes, Vendedores);

#endregion

#region Sub-reporte: Devoluciones

/// <summary>
/// Filtros comunes para consulta y exportación del sub-reporte de Devoluciones.
/// </summary>
public record ReporteAlertasDevolucionesFiltrosRequest(
    TipoReporteAlertas TipoReporte,
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null
) : ReporteAlertasFiltrosRequestBase(TipoReporte, FechaHasta, FechaDesde, Sponsors, GruposProducto, Productos, Planes);

/// <summary>
/// Request para consultar el sub-reporte de Devoluciones
/// </summary>
public record ReporteAlertasDevolucionesConsultaRequest(
    TipoReporteAlertas TipoReporte,
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null
) : ReporteAlertasDevolucionesFiltrosRequest(TipoReporte, FechaHasta, FechaDesde, Sponsors, GruposProducto, Productos, Planes);

/// <summary>
/// Item del sub-reporte de Devoluciones.
/// Los campos de zonificación se agregan dinámicamente desde DESCRIPCION_JSON.
/// </summary>
public class ReporteAlertasDevolucionesItemDto
{
    [ExcelColumn(Hidden = true)]
    public string? ZonificacionSponsor { get; set; }

    public string? IdentificacionTitular { get; set; }
    public string? NombreTitular { get; set; }
    public decimal ValoresDevueltos { get; set; }
    public string? Estado { get; set; }
    public string? FechaCancelacion { get; set; }
    public string? IdentificacionVendedor { get; set; }
    public string? NombreVendedor { get; set; }
    public string? Sucursal { get; set; }
    public string? FechaUltimaDevolucion { get; set; }

    [JsonExtensionData]
    [ExcelColumn(Hidden = true)]
    public Dictionary<string, object>? CamposDinamicos { get; set; }
}

/// <summary>
/// Request para exportar el sub-reporte de Devoluciones
/// </summary>
public record ReporteAlertasDevolucionesExportarRequest(
    TipoReporteAlertas TipoReporte,
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null
) : ReporteAlertasDevolucionesFiltrosRequest(TipoReporte, FechaHasta, FechaDesde, Sponsors, GruposProducto, Productos, Planes);

#endregion

#endregion

#region Reporte de Movimiento de Agencias - DTOs

/// <summary>
/// Filtros comunes para consulta y exportación del Reporte de Movimiento de Agencias.
/// </summary>
public record ReporteMovimientoAgenciasFiltrosRequest(
    string FechaHasta,
    List<string>? Sponsors = null,
    string? FechaDesde = null,
    List<string>? Perfiles = null,
    List<string>? NombreUsuario = null,
    [property: System.Text.Json.Serialization.JsonPropertyName("seleccionadoTodos")]
    List<string>? SeleccionadoTodos = null
) : ReporteFiltrosBase;

/// <summary>
/// Request para consultar Reporte de Movimiento de Agencias (solo filtros, sin paginación).
/// La paginación se maneja mediante query parameters en la URL (?pagina=1&tamanoPagina=25)
/// </summary>
public record ReporteMovimientoAgenciasConsultaRequest(
    string FechaHasta,
    List<string>? Sponsors = null,
    string? FechaDesde = null,
    List<string>? Perfiles = null,
    List<string>? NombreUsuario = null,
    List<string>? SeleccionadoTodos = null
) : ReporteMovimientoAgenciasFiltrosRequest(FechaHasta, Sponsors, FechaDesde, Perfiles, NombreUsuario, SeleccionadoTodos);

/// <summary>
/// Item individual de resultado de Reporte de Movimiento de Agencias
/// Contiene los campos obligatorios del reporte
/// </summary>
public class ReporteMovimientoAgenciasItemDto
{
    [ExcelColumn(Name = "PERFIL", Order = 1)]
    public string? Perfil { get; set; }

    [ExcelColumn(Name = "IDENTIFICACIÓN VENDEDOR", Order = 2)]
    public string? IdentificacionVendedor { get; set; }

    [ExcelColumn(Name = "NOMBRE EJECUTIVO", Order = 3)]
    public string? NombreVendedor { get; set; }

    [ExcelColumn(Name = "SUCURSAL", Order = 4)]
    public string? Sucursal { get; set; }

    [ExcelColumn(Name = "DÍAS EN SUCURSAL", Order = 5)]
    public string? DiasEnSucursal { get; set; }

    [ExcelColumn(Name = "FECHAS EN SUCURSAL", Order = 6)]
    public string? FechasEnSucursal { get; set; }

    [ExcelColumn(Hidden = true)]
    public string? NombreAgencia { get; set; }

    [JsonExtensionData]
    [ExcelColumn(Hidden = true)]
    public Dictionary<string, object>? CamposDinamicos { get; set; }
}

/// <summary>
/// Request para exportar Reporte de Movimiento de Agencias
/// </summary>
public record ReporteMovimientoAgenciasExportarRequest(
    string FechaHasta,
    List<string>? Sponsors = null,
    string? FechaDesde = null,
    List<string>? Perfiles = null,
    List<string>? NombreUsuario = null,
    List<string>? SeleccionadoTodos = null
) : ReporteMovimientoAgenciasFiltrosRequest(FechaHasta, Sponsors, FechaDesde, Perfiles, NombreUsuario, SeleccionadoTodos);

#endregion

#region Reporte de Siniestros - DTOs

/// <summary>
/// Filtros comunes para consulta y exportación del Reporte de Siniestros.
/// </summary>
public record ReporteSiniestrosFiltrosRequest(
    string? FechaHasta = null,
    string? FechaDesde = null,
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    string? IdentificacionTitular = null,
    string? NombreTitular = null,
    List<string>? EstadoSiniestro = null,
    List<string>? GrupoEstado = null,
    [property: System.Text.Json.Serialization.JsonPropertyName("transaccion")]
    List<string>? Transaccion = null,
    [property: System.Text.Json.Serialization.JsonPropertyName("seleccionadoTodos")]
    List<string>? SeleccionadoTodos = null
) : ReporteFiltrosBase;

/// <summary>
/// Request para consultar Reporte de Siniestros (solo filtros, sin paginación).
/// La paginación se maneja mediante query parameters en la URL (?pagina=1&tamanoPagina=25)
/// </summary>
public record ReporteSiniestrosConsultaRequest(
    string? FechaHasta = null,
    string? FechaDesde = null,
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    string? IdentificacionTitular = null,
    string? NombreTitular = null,
    List<string>? EstadoSiniestro = null,
    List<string>? GrupoEstado = null,
    List<string>? Transaccion = null,
    List<string>? SeleccionadoTodos = null
) : ReporteSiniestrosFiltrosRequest(FechaHasta, FechaDesde, Sponsors, GruposProducto, Productos, Planes, IdentificacionTitular, NombreTitular, EstadoSiniestro, GrupoEstado, Transaccion, SeleccionadoTodos);

/// <summary>
/// Item individual de resultado de Reporte de Siniestros
/// Contiene solo los campos necesarios para el reporte en el orden especificado
/// Las fechas se devuelven formateadas como string: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
/// </summary>
public record ReporteSiniestrosItemDto(
    [property: ExcelColumn(Name = "NÚMERO DE SINIESTRO", Order = 1)]
    string? NumeroSiniestro,
    [property: ExcelColumn(Name = "SPONSOR", Order = 2)]
    string? Sponsor,
    [property: ExcelColumn(Name = "PÓLIZA", Order = 3)]
    string? Poliza,
    [property: ExcelColumn(Name = "GRUPO DE PRODUCTO", Order = 4)]
    string? GrupoProducto,
    [property: ExcelColumn(Name = "PRODUCTO", Order = 5)]
    string? Producto,
    [property: ExcelColumn(Name = "PLAN", Order = 6)]
    string? Plan,
    [property: ExcelColumn(Name = "PROVINCIA SINIESTRO", Order = 7)]
    string? ProvinciaSiniestro,
    [property: ExcelColumn(Name = "CIUDAD SINIESTRO", Order = 8)]
    string? CiudadSiniestro,
    [property: ExcelColumn(Name = "NÚM. CERTIFICADO", Order = 9)]
    string? NumeroCertificado,
    [property: ExcelColumn(Name = "IDENTIFICACIÓN TITULAR", Order = 10)]
    string? IdentificacionTitular,
    [property: ExcelColumn(Name = "NOMBRE TITULAR", Order = 11)]
    string? NombreTitular,
    [property: ExcelColumn(Name = "FECHA DE NOTIFICACIÓN SINIESTRO", Order = 12)]
    string? FechaNotificacionSiniestro,
    [property: ExcelColumn(Name = "FECHA SINIESTRO", Order = 13)]
    string? FechaSiniestro,
    [property: ExcelColumn(Name = "TIPO COBERTURA", Order = 14)]
    string? TipoCobertura,
    [property: ExcelColumn(Name = "COBERTURA", Order = 15)]
    string? Cobertura,
    [property: ExcelColumn(Name = "DIAGNÓSTICO", Order = 16)]
    string? Diagnostico,
    [property: ExcelColumn(Name = "NÚM. LIQUIDACIÓN", Order = 17)]
    string? NumeroLiquidacion,
    [property: ExcelColumn(Name = "FECHA ENTREGA DOCUMENTOS", Order = 18)]
    string? FechaEntregaDocumentos,
    [property: ExcelColumn(Name = "VALOR SINIESTRO", Order = 19)]
    decimal? ValorSiniestro,
    [property: ExcelColumn(Name = "VALOR DEDUCIBLE", Order = 20)]
    decimal? ValorDeducible,
    [property: ExcelColumn(Name = "VALOR A PAGAR", Order = 21)]
    decimal? ValorAPagar,
    [property: ExcelColumn(Name = "VALOR PAGADO", Order = 22)]
    decimal? ValorPagado,
    [property: ExcelColumn(Name = "VALOR PENDIENTE DE PAGO", Order = 23)]
    decimal? ValorPendientePago,
    [property: ExcelColumn(Name = "ESTADO SINIESTRO", Order = 24)]
    string? EstadoSiniestro,
    [property: ExcelColumn(Name = "FECHA ÚLTIMO PAGO", Order = 25)]
    string? FechaUltimoPago,
    [property: ExcelColumn(Name = "NÚM. DÍAS ASEGURADORA", Order = 26)]
    int? NumDiasAseguradora,
    [property: ExcelColumn(Name = "IDENTIFICACIÓN CONTRATANTE", Order = 27)]
    string? IdentificacionContratante,
    [property: ExcelColumn(Name = "NOMBRE CONTRATANTE", Order = 28)]
    string? NombreContratante,
    [property: ExcelColumn(Name = "ID ESTADO SINIESTRO", Order = 29, Hidden = true)]
    string? IdEstadoSiniestro,
    [property: ExcelColumn(Name = "FECHA INGRESO RECLAMO", Order = 30, Hidden = true)]
    string? FechaIngresoReclamo,
    [property: ExcelColumn(Name = "NOMBRE ASEGURADORA", Order = 31, Hidden = true)]
    string? NombreAseguradora = null
);

/// <summary>
/// Request para exportar Reporte de Siniestros
/// </summary>
public record ReporteSiniestrosExportarRequest(
    string? FechaHasta = null,
    string? FechaDesde = null,
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    string? IdentificacionTitular = null,
    string? NombreTitular = null,
    List<string>? EstadoSiniestro = null,
    List<string>? GrupoEstado = null,
    List<string>? Transaccion = null,
    List<string>? SeleccionadoTodos = null
) : ReporteSiniestrosFiltrosRequest(FechaHasta, FechaDesde, Sponsors, GruposProducto, Productos, Planes, IdentificacionTitular, NombreTitular, EstadoSiniestro, GrupoEstado, Transaccion, SeleccionadoTodos);

#endregion

#region Reporte de Digitalización - DTOs

/// <summary>
/// Valores permitidos para el filtro de estado de documentos (columna DOCUMENTO_DIGITALIZADO).
/// </summary>
public static class EstadoDocumentosFiltro
{
    /// <summary>Incluye digitalizados y pendientes (sin filtrar por DOCUMENTO_DIGITALIZADO).</summary>
    public const string Todos = "todos";

    /// <summary>DOCUMENTO_DIGITALIZADO no es null ni vacío.</summary>
    public const string Digitalizados = "digitalizados";

    /// <summary>DOCUMENTO_DIGITALIZADO es null o vacío.</summary>
    public const string Pendientes = "pendientes";
}

/// <summary>
/// Filtros comunes para consulta y exportación del Reporte de Digitalización.
/// FiltrosDinamicos vía JsonExtensionData (patrón directo, igual que Ventas Desempeño).
/// Zonificación (region, zona, agencia) y asesor se envían en el body como campos extra y van a FiltrosDinamicos.
/// Asesor se filtra por ID_VENDEDOR; el resto por ID_JSON.
/// seleccionadoTodos: cuando contiene "región"/"zona"/"agencia"/"productos"/"gruposProducto"/"asesor" indica "todos seleccionados" y no se aplica ese filtro.
/// Cuando identificacionTitular tiene valor, fechaHasta es opcional: se busca solo por IDENTIFICACION_TITULAR sin filtrar por fechas.
/// </summary>
public record ReporteDigitalizacionFiltrosRequest(
    string? FechaHasta = null,
    string? FechaDesde = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Sponsors = null,
    string? Estado = null,
    string? IdentificacionTitular = null,
    string? Documentos = null,
    List<string>? GruposProducto = null,
    List<string>? SeleccionadoTodos = null
) : ReporteFiltrosBase;

/// <summary>
/// Request para consultar Reporte de Digitalización (solo filtros, sin paginación).
/// La paginación se maneja mediante query parameters en la URL (?pagina=1&tamanoPagina=25).
/// Documentos: "todos" (sin filtro), "digitalizados" (DOCUMENTO_DIGITALIZADO != null/''), "pendientes" (DOCUMENTO_DIGITALIZADO == null/'').
/// </summary>
public record ReporteDigitalizacionConsultaRequest(
    string? FechaHasta = null,
    string? FechaDesde = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Sponsors = null,
    string? Estado = null,
    string? IdentificacionTitular = null,
    string? Documentos = null,
    List<string>? GruposProducto = null,
    List<string>? SeleccionadoTodos = null
) : ReporteDigitalizacionFiltrosRequest(FechaHasta, FechaDesde, Productos, Planes, Sponsors, Estado, IdentificacionTitular, Documentos, GruposProducto, SeleccionadoTodos);

/// <summary>
/// Request para exportar Reporte de Digitalización.
/// </summary>
public record ReporteDigitalizacionExportarRequest(
    string? FechaHasta = null,
    string? FechaDesde = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Sponsors = null,
    string? Estado = null,
    string? IdentificacionTitular = null,
    string? Documentos = null,
    List<string>? GruposProducto = null,
    List<string>? SeleccionadoTodos = null
) : ReporteDigitalizacionFiltrosRequest(FechaHasta, FechaDesde, Productos, Planes, Sponsors, Estado, IdentificacionTitular, Documentos, GruposProducto, SeleccionadoTodos);

/// <summary>
/// Item individual de resultado de Reporte de Digitalización
/// Contiene solo los campos necesarios para el reporte
/// Las fechas se devuelven formateadas como string: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
/// </summary>
public record ReporteDigitalizacionItemDto(
    [property: ExcelColumn(Name = "N° CERTIFICADO", Order = 0)]
    string? NumeroCertificado,
    [property: ExcelColumn(Name = "IDENTIFICACIÓN TITULAR", Order = 0)]
    string? IdentificacionTitular,
    [property: ExcelColumn(Name = "NOMBRE TITULAR", Order = 0)]
    string? NombreTitular,
    [property: ExcelColumn(Name = "FECHA DIGITALIZACIÓN", Order = 1)]
    string? FechaDigitalizacion,
    [property: ExcelColumn(Name = "FECHA VENTA", Order = 2)]
    string? FechaVenta,
    [property: ExcelColumn(Name = "ESTADO", Order = 3)]
    string? Estado,
    [property: ExcelColumn(Name = "SPONSOR", Order = 4)]
    string? Sponsor,
    [property: ExcelColumn(Hidden = true)]
    string? Sucursal,
    [property: ExcelColumn(Name = "ID GRUPO PRODUCTO", Order = 6, Hidden = true)]
    short? IdGrupoProducto = null,
    [property: ExcelColumn(Name = "GRUPO PRODUCTO", Order = 7)]
    string? GrupoProducto = null,
    [property: ExcelColumn(Name = "ID PRODUCTO", Order = 8, Hidden = true)]
    int? IdProducto = null,
    [property: ExcelColumn(Name = "PRODUCTO", Order = 9)]
    string? Producto = null,
    [property: ExcelColumn(Name = "PLAN", Order = 10)]
    string? Plan = null,
    [property: ExcelColumn(Hidden = true)]
    Dictionary<string, object>? CamposDinamicos = null,
    [property: ExcelColumn(Name = "IDENTIFICACIÓN VENDEDOR", Order = 14)]
    string? IdentificacionVendedor = null,
    [property: ExcelColumn(Name = "NOMBRE VENDEDOR", Order = 15)]
    string? NombreVendedor = null,
    [property: ExcelColumn(Name = "DOCUMENTOS DIGITALIZADOS", Order = 16)]
    string? DocumentoDigitalizado = null,
    [property: ExcelColumn(Name = "NÚMERO DOCUMENTOS", Order = 17)]
    long? NumeroDocumento = null,
    [property: System.Text.Json.Serialization.JsonIgnore]
    [property: ExcelColumn(Hidden = true)]
    string? DescripcionJson = null
);

#endregion

#region Reporte de Requerimientos - DTOs

/// <summary>
/// Filtros comunes para consulta y exportación del Reporte de Requerimientos.
/// </summary>
public record ReporteRequerimientosFiltrosRequest(
    string? FechaHasta = null,
    string? FechaDesde = null,
    List<string>? Estados = null,
    List<string>? TiposSolicitud = null,
    List<string>? Sponsors = null,
    string? Usuario = null,
    string? TipoUsuario = null
) : ReporteFiltrosBase;

/// <summary>
/// Request para consultar Reporte de Requerimientos (solo filtros, sin paginación)
/// La paginación se maneja mediante query parameters en la URL (?pagina=1&tamanoPagina=25)
/// </summary>
public record ReporteRequerimientosConsultaRequest(
    string? FechaHasta = null,
    string? FechaDesde = null,
    List<string>? Estados = null,
    List<string>? TiposSolicitud = null,
    List<string>? Sponsors = null,
    string? Usuario = null,
    string? TipoUsuario = null
) : ReporteRequerimientosFiltrosRequest(FechaHasta, FechaDesde, Estados, TiposSolicitud, Sponsors, Usuario, TipoUsuario);

/// <summary>
/// Item individual de resultado de Reporte de Requerimientos
/// Contiene solo los campos necesarios para el reporte
/// Las fechas se devuelven formateadas como string: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
/// </summary>
public record ReporteRequerimientosItemDto(
    [property: ExcelColumn(Name = "FECHA NOTIFICACIÓN", Order = 1)]
    string? FechaNotificacionRequerimiento,
    [property: ExcelColumn(Name = "IDENTIFICACIÓN TITULAR", Order = 2)]
    string? IdentificacionTitular,
    [property: ExcelColumn(Name = "NOMBRE TITULAR", Order = 3)]
    string? NombreTutular,
    [property: ExcelColumn(Name = "SOLICITUD", Order = 4)]
    string? Solicitud,
    [property: ExcelColumn(Name = "PRODUCTO", Order = 5)]
    string? Producto,
    [property: ExcelColumn(Name = "PLAN", Order = 6)]
    string? Plan,
    [property: ExcelColumn(Name = "NOMBRE SOLICITANTE", Order = 7)]
    string? NombreSolicitante,
    [property: ExcelColumn(Name = "RELACIÓN CON TITULAR", Order = 8)]
    string? RelacionTitular,
    [property: ExcelColumn(Name = "TELÉFONO", Order = 9)]
    string? TelefonoSolicitante,
    [property: ExcelColumn(Name = "GESTOR SOLICITUD", Order = 10)]
    string? GestorSolicitud,
    [property: ExcelColumn(Name = "EJECUTIVO DE ATENCIÓN", Order = 11)]
    string? EjecutivoAtencion,
    [property: ExcelColumn(Name = "OBSERVACIÓN", Order = 12)]
    string? Observacion,
    [property: ExcelColumn(Name = "ESTADO", Order = 13)]
    string? Estado,

    // Campos adicionales no solicitados en la vista principal pero que pueden ser útiles
    [property: ExcelColumn(Hidden = true)] string? TipoSolicitud = null,
    [property: ExcelColumn(Hidden = true)] string? IdEstado = null,
    [property: ExcelColumn(Hidden = true)] string? IdTipoEvento = null,
    [property: ExcelColumn(Hidden = true)] string? IdentificacionSolicitante = null,
    [property: ExcelColumn(Hidden = true)] string? IdSponsor = null,
    [property: ExcelColumn(Hidden = true)] string? Sponsor = null,
    [property: ExcelColumn(Hidden = true)] string? IdGestorSolicitud = null,
    [property: ExcelColumn(Hidden = true)] string? ObservacionFechaUsuario = null,
    [property: ExcelColumn(Hidden = true)] string? FechaCarga = null,
    [property: ExcelColumn(Hidden = true)] string? IdCliente = null,
    [property: ExcelColumn(Hidden = true)] string? IdPlan = null,
    [property: ExcelColumn(Hidden = true)] string? IdProducto = null,
    [property: ExcelColumn(Hidden = true)] string? SponsorId = null
);

/// <summary>
/// Request para exportar Reporte de Requerimientos
/// </summary>
public record ReporteRequerimientosExportarRequest(
    string? FechaHasta = null,
    string? FechaDesde = null,
    List<string>? Estados = null,
    List<string>? TiposSolicitud = null,
    List<string>? Sponsors = null,
    string? Usuario = null,
    string? TipoUsuario = null
) : ReporteRequerimientosFiltrosRequest(FechaHasta, FechaDesde, Estados, TiposSolicitud, Sponsors, Usuario, TipoUsuario);

#endregion

#region Reporte Liquidación - DTOs

/// <summary>
/// Filtro común para reportes de liquidación con período año-mes (formato yyyy-MM).
/// Base reutilizable para Resumen, Mensual por Producto y Distribución de Primas.
/// </summary>
public record ReporteLiquidacionFiltrosBaseRequest(string FechaAnioMes) : ReporteFiltrosBase;

/// <summary>
/// Reporte de Liquidación Resumen
/// </summary>
public record ReporteLiquidacionResumenConsultaRequest(string FechaAnioMes) : ReporteLiquidacionFiltrosBaseRequest(FechaAnioMes);
public record ReporteLiquidacionResumenExportarRequest(string FechaAnioMes) : ReporteLiquidacionFiltrosBaseRequest(FechaAnioMes);

/// <summary>
/// Item del Reporte de Liquidación Resumen
/// </summary>
public class ReporteLiquidacionResumenItemDto
{
    [property: ExcelColumn(Name = "FECHA AÑO MES", Order = 1)]
    public string? FechaAnioMes { get; set; }

    [property: ExcelColumn(Name = "SPONSOR", Order = 2)]
    public string? Sponsor { get; set; }

    [property: ExcelColumn(Name = "PRODUCTO", Order = 3)]
    public string? Producto { get; set; }

    [property: ExcelColumn(Name = "PLANES VENDIDO", Order = 4)]
    public decimal? PlanesVendido { get; set; }

    [property: ExcelColumn(Name = "COBROS REALIZADOS", Order = 5)]
    public decimal? CobrosRealizados { get; set; }

    [property: ExcelColumn(Name = "PRIMEROS PAGOS", Order = 6)]
    public decimal? PrimerosPagos { get; set; }

    [property: ExcelColumn(Name = "PAGOS RECURRENTES", Order = 7)]
    public decimal? PagosRecurrentes { get; set; }

    [property: ExcelColumn(Name = "NO COBRADOS", Order = 8)]
    public decimal? NoCobrados { get; set; }

    [property: ExcelColumn(Name = "TOTAL SD", Order = 9)]
    public decimal? TotalSd { get; set; }

    [property: ExcelColumn(Name = "DEVOLUCIONES", Order = 10)]
    public decimal? Devoluciones { get; set; }

    [property: ExcelColumn(Name = "TOTAL VENTAS", Order = 11)]
    public decimal? TotalVentas { get; set; }

    [property: ExcelColumn(Name = "CMP VALOR NOTAS", Order = 12)]
    public decimal? CmpValorNotas { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? IdJson { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? DescripcionJson { get; set; }
}

/// <summary>
/// Reporte de Liquidación Mensual por Producto
/// </summary>
public record ReporteLiquidacionMensualProductoConsultaRequest(string FechaAnioMes) : ReporteLiquidacionFiltrosBaseRequest(FechaAnioMes);
public record ReporteLiquidacionMensualProductoExportarRequest(string FechaAnioMes) : ReporteLiquidacionFiltrosBaseRequest(FechaAnioMes);

/// <summary>
/// Item del Reporte de Liquidación Mensual por Producto
/// </summary>
public class ReporteLiquidacionMensualProductoItemDto
{
    [property: ExcelColumn(Name = "FECHA AÑO MES", Order = 1)]
    public string? FechaAnioMes { get; set; }

    [property: ExcelColumn(Name = "SPONSOR", Order = 2)]
    public string? Sponsor { get; set; }

    [property: ExcelColumn(Name = "PRODUCTO", Order = 3)]
    public string? Producto { get; set; }

    [property: ExcelColumn(Name = "MONTO TOTAL", Order = 4)]
    public decimal? MontoTotal { get; set; }

    [property: ExcelColumn(Name = "NÚMERO PAGOS", Order = 5)]
    public decimal? NumeroPagos { get; set; }

    [property: ExcelColumn(Name = "TARIFA VIGENTE", Order = 6)]
    public string? TarifaVigente { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? IdJson { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? DescripcionJson { get; set; }
}

/// <summary>
/// Reporte de Liquidación Distribución de Primas
/// </summary>
public record ReporteLiquidacionDistribucionPrimasConsultaRequest(string FechaAnioMes) : ReporteLiquidacionFiltrosBaseRequest(FechaAnioMes);
public record ReporteLiquidacionDistribucionPrimasExportarRequest(string FechaAnioMes) : ReporteLiquidacionFiltrosBaseRequest(FechaAnioMes);

/// <summary>
/// Item del Reporte de Liquidación Distribución de Primas
/// </summary>
public class ReporteLiquidacionDistribucionPrimasItemDto
{
    [property: ExcelColumn(Name = "FECHA AÑO MES", Order = 1)]
    public string? FechaAnioMes { get; set; }

    [property: ExcelColumn(Name = "ID PLAN PRODUCTO", Order = 2)]
    public int? IdPlanProducto { get; set; }

    [property: ExcelColumn(Name = "SPONSOR", Order = 3)]
    public string? Sponsor { get; set; }

    [property: ExcelColumn(Name = "MONTO TOTAL", Order = 4)]
    public decimal? MontoTotal { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? IdJson { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? DescripcionJson { get; set; }
}

/// <summary>
/// Request para consultar el Reporte de Liquidación Totales Cabecera (sl_rp_liquidacion_totales_cabecera).
/// Alineado con ventas/consultar sin zonificación ni vendedores.
/// </summary>
public record LiquidacionTotalesCabeceraConsultaRequest(
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Sponsors = null,
    List<string>? GrupoProducto = null
) : ReporteFiltrosBase;

/// <summary>
/// Request para exportar el Reporte de Liquidación Totales Cabecera (mismo filtros que consulta).
/// </summary>
public record LiquidacionTotalesCabeceraExportarRequest(
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Sponsors = null,
    List<string>? GrupoProducto = null
) : ReporteFiltrosBase;

/// <summary>
/// Ítem del Reporte de Liquidación Totales Cabecera (agrupado por sponsor, producto, grupo producto, plan).
/// </summary>
public class LiquidacionTotalesCabeceraItemDto
{
    [property: ExcelColumn(Name = "SPONSOR", Order = 1)]
    public string? Sponsor { get; set; }

    [property: ExcelColumn(Name = "PRODUCTO", Order = 2)]
    public string? Producto { get; set; }

    [property: ExcelColumn(Name = "GRUPO PRODUCTO", Order = 3)]
    public string? GrupoProducto { get; set; }

    [property: ExcelColumn(Name = "PLAN", Order = 4)]
    public string? Plan { get; set; }

    [property: ExcelColumn(Name = "TOTAL PAGOS", Order = 5)]
    public decimal? TotalPagos { get; set; }

    [property: ExcelColumn(Name = "TOTAL DEVOLUCIONES", Order = 6)]
    public decimal? TotalDevoluciones { get; set; }

    [property: ExcelColumn(Name = "TOTAL NÚMERO PAGOS", Order = 7)]
    public long? TotalNumeroPagos { get; set; }

    [property: ExcelColumn(Name = "TOTAL NÚMERO DEVOLUCIONES", Order = 8)]
    public long? TotalNumeroDevoluciones { get; set; }

    [property: ExcelColumn(Name = "VENTA TOTAL", Order = 9)]
    public decimal? VentaTotal { get; set; }
}

/// <summary>
/// Ítem del reporte de liquidación totales prima (<c>sl_rp_liquidacion_totales_prima</c>).
/// Agrupado por dimensiones de negocio, prima y total tarifa; incluye sumas de prima y monto pagado (estado de pago 6).
/// </summary>
public class LiquidacionTotalesPrimaItemDto
{
    /// <summary>
    /// Nombre comercial del sponsor (<c>CMP_NOMBRE_EMPRESA</c>).
    /// </summary>
    [property: ExcelColumn(Name = "SPONSOR", Order = 1)]
    public string? Sponsor { get; set; }

    /// <summary>
    /// Nombre del producto (<c>CMP_PRODUCTO</c>).
    /// </summary>
    [property: ExcelColumn(Name = "PRODUCTO", Order = 2)]
    public string? Producto { get; set; }

    /// <summary>
    /// Nombre del grupo de producto (<c>CMP_NOMBRE_GRUPO_PRODUCTO</c>).
    /// </summary>
    [property: ExcelColumn(Name = "GRUPO PRODUCTO", Order = 3)]
    public string? GrupoProducto { get; set; }

    /// <summary>
    /// Descripción del plan.
    /// </summary>
    [property: ExcelColumn(Name = "PLAN", Order = 4)]
    public string? Plan { get; set; }

    /// <summary>
    /// Prima por dimensión de agrupación (valor del grupo).
    /// </summary>
    [property: ExcelColumn(Name = "PRIMA", Order = 5)]
    public decimal? Prima { get; set; }

    /// <summary>
    /// Suma de <c>PRIMA</c> en el grupo.
    /// </summary>
    [property: ExcelColumn(Name = "TOTAL PRIMA", Order = 6)]
    public decimal TotalPrima { get; set; }

    /// <summary>
    /// Total tarifa del grupo (<c>TOTAL_TARIFA</c>).
    /// </summary>
    [property: ExcelColumn(Name = "TOTAL TARIFA", Order = 7)]
    public decimal? TotalTarifa { get; set; }

    /// <summary>
    /// Suma de <c>CMP_MONTO</c> cuando <c>ID_ESTADO_DE_PAGO</c> = 6.
    /// </summary>
    [property: ExcelColumn(Name = "TOTAL PAGADO", Order = 8)]
    public decimal TotalPagado { get; set; }

    /// <summary>
    /// Identificador de empresa (sponsor).
    /// </summary>
    [property: ExcelColumn(Name = "ID EMPRESA", Order = 9)]
    public short? IdEmpresa { get; set; }

    /// <summary>
    /// Identificador de producto.
    /// </summary>
    [property: ExcelColumn(Name = "ID PRODUCTO", Order = 10)]
    public int? IdProducto { get; set; }

    /// <summary>
    /// Identificador de plan producto.
    /// </summary>
    [property: ExcelColumn(Name = "ID PLAN PRODUCTO", Order = 11)]
    public int? IdPlanProducto { get; set; }

    /// <summary>
    /// Identificador de grupo de producto.
    /// </summary>
    [property: ExcelColumn(Name = "ID GRUPO PRODUCTO", Order = 12)]
    public short? IdGrupoProducto { get; set; }
}

/// <summary>
/// Ítem del Reporte de Liquidación Pagos Mensuales Primer Pago Desglose (sl_rp_liquidacion_pagos_mensuales_primer_pago_desglose).
/// Agrupado por MES, ANIO y MES_LETRAS. Los identificadores de empresa, producto y plan no están en el SELECT agregado en Fabric y se devuelven como null en cada ítem.
/// </summary>
public class LiquidacionPagosMensualesPrimerPagoDesgloseItemDto
{
    [property: ExcelColumn(Name = "ID EMPRESA", Order = 1)]
    public short? IdEmpresa { get; set; }

    [property: ExcelColumn(Name = "ID PRODUCTO", Order = 2)]
    public int? IdProducto { get; set; }

    [property: ExcelColumn(Name = "ID GRUPO PRODUCTO", Order = 3)]
    public short? IdGrupoProducto { get; set; }

    [property: ExcelColumn(Name = "ID PLAN PRODUCTO", Order = 4)]
    public int? IdPlanProducto { get; set; }

    [property: ExcelColumn(Name = "ID PLAN DETALLE", Order = 5)]
    public int? IdPlanDetalle { get; set; }

    [property: ExcelColumn(Name = "MES", Order = 6)]
    public int? Mes { get; set; }

    [property: ExcelColumn(Name = "AÑO", Order = 7)]
    public int? Anio { get; set; }

    [property: ExcelColumn(Name = "MES LETRAS", Order = 8)]
    public string? MesLetras { get; set; }

    [property: ExcelColumn(Name = "CANTIDAD", Order = 9)]
    public int Cantidad { get; set; }
}

/// <summary>
/// Ítem del Reporte de Liquidación Pagos Mensuales Segundo Pago Desglose (sl_rp_liquidacion_pagos_mensuales_segundo_pago_desglose).
/// Agrupado por ID_EMPRESA, ID_PRODUCTO, ID_GRUPO_PRODUCTO, ID_PLAN_PRODUCTO, ID_PLAN_DETALLE, MES, ANIO, MES_LETRAS (filtro PRIMER_PAGO = 0).
/// </summary>
public class LiquidacionPagosMensualesSegundoPagoDesgloseItemDto
{
    [property: ExcelColumn(Name = "ID EMPRESA", Order = 1)]
    public short? IdEmpresa { get; set; }

    [property: ExcelColumn(Name = "ID PRODUCTO", Order = 2)]
    public int? IdProducto { get; set; }

    [property: ExcelColumn(Name = "ID GRUPO PRODUCTO", Order = 3)]
    public short? IdGrupoProducto { get; set; }

    [property: ExcelColumn(Name = "ID PLAN PRODUCTO", Order = 4)]
    public int? IdPlanProducto { get; set; }

    [property: ExcelColumn(Name = "ID PLAN DETALLE", Order = 5)]
    public int? IdPlanDetalle { get; set; }

    [property: ExcelColumn(Name = "MES", Order = 6)]
    public int? Mes { get; set; }

    [property: ExcelColumn(Name = "AÑO", Order = 7)]
    public int? Anio { get; set; }

    [property: ExcelColumn(Name = "MES LETRAS", Order = 8)]
    public string? MesLetras { get; set; }

    [property: ExcelColumn(Name = "CANTIDAD", Order = 9)]
    public int Cantidad { get; set; }
}

/// <summary>
/// Ítem del Reporte de Liquidación Cabecera Sub Detalle Diario (sl_rp_liquidacion_cabecera_sub_detalle_diario).
/// Agrupado por ID_EMPRESA, NOMBRE_EMPRESA, ID_PRODUCTO, ID_GRUPO_PRODUCTO, ID_PLAN_PRODUCTO, PRODUCTO, FECHA_ANIO;
/// filtro por rango de FECHA_VIGENCIA (inclusive). Tarifas distintas concatenadas como en COLLECT_SET + CONCAT_WS.
/// </summary>
public class LiquidacionCabeceraSubDetalleDiarioItemDto
{
    [property: ExcelColumn(Name = "ID EMPRESA", Order = 1)]
    public short? IdEmpresa { get; set; }

    [property: ExcelColumn(Name = "NOMBRE EMPRESA", Order = 2)]
    public string? NombreEmpresa { get; set; }

    [property: ExcelColumn(Name = "ID PRODUCTO", Order = 3)]
    public int? IdProducto { get; set; }

    [property: ExcelColumn(Name = "ID GRUPO PRODUCTO", Order = 4)]
    public short? IdGrupoProducto { get; set; }

    [property: ExcelColumn(Name = "ID PLAN PRODUCTO", Order = 5)]
    public int? IdPlanProducto { get; set; }

    [property: ExcelColumn(Name = "PRODUCTO", Order = 6)]
    public string? Producto { get; set; }

    [property: ExcelColumn(Name = "PLANES VENDIDO", Order = 7)]
    public int PlanesVendido { get; set; }

    [property: ExcelColumn(Name = "TARIFA", Order = 8)]
    public string? Tarifa { get; set; }

    [property: ExcelColumn(Name = "FECHA AÑO", Order = 9)]
    public string? FechaAnio { get; set; }

    [property: ExcelColumn(Name = "FECHA DESDE", Order = 10)]
    public DateTime? FechaDesde { get; set; }

    [property: ExcelColumn(Name = "FECHA HASTA", Order = 11)]
    public DateTime? FechaHasta { get; set; }
}

/// <summary>
/// Parámetros de consulta en query string para el reporte cobros no realizados desglose (<c>POST .../consultar?...</c>, sin body).
/// El mes del periodo se toma de <see cref="FechaHasta"/> (cualquier día del mes, formato dd/MM/yyyy).
/// Listas opcionales: repetir el parámetro (<c>?sponsors=42&amp;sponsors=43</c>) o un valor por clave según el cliente HTTP.
/// </summary>
public sealed class CobrosNoRealizadosDesgloseConsultaQuery
{
    /// <summary>
    /// Fecha que define el mes del periodo (obligatoria).
    /// </summary>
    public string FechaHasta { get; set; } = string.Empty;

    /// <summary>
    /// Filtro opcional por <c>ID_PRODUCTO</c>.
    /// </summary>
    public List<string>? Productos { get; set; }

    /// <summary>
    /// Filtro opcional por <c>ID_PLAN_PRODUCTO</c>.
    /// </summary>
    public List<string>? Planes { get; set; }

    /// <summary>
    /// Filtro opcional por <c>ID_EMPRESA</c> (sponsor).
    /// </summary>
    public List<string>? Sponsors { get; set; }

    /// <summary>
    /// Filtro opcional por <c>ID_GRUPO_PRODUCTO</c>.
    /// </summary>
    public List<string>? GrupoProducto { get; set; }

    /// <summary>
    /// Construye el request usado por repositorio y caso de uso (este reporte no utiliza <c>FechaDesde</c>).
    /// </summary>
    /// <returns>Request de facturación reutilizado por el repositorio de cobros no realizados.</returns>
    public LiquidacionTotalesCabeceraConsultaRequest ComoLiquidacionTotalesCabeceraConsultaRequest()
    {
        return new LiquidacionTotalesCabeceraConsultaRequest(
            FechaHasta,
            FechaDesde: null,
            Productos,
            Planes,
            Sponsors,
            GrupoProducto);
    }
}

/// <summary>
/// Ítem del Reporte de Liquidación Cobros No Realizados Desglose (sl_rp_liquidacion_cobros_no_realizados_desgloce).
/// Lista agregada: <c>GROUP BY ID</c> (mes de <c>FECHA_VIGENCIA</c>), <c>FECHA</c> (<c>MES_LETRAS</c>); <c>CANTIDAD</c> = <c>COUNT(ID_CLIENTE_PLAN_PRODUCTO)</c>; orden por ID.
/// La propiedad <see cref="Anio"/> no forma parte del resultado del query actual; se mantiene nula por compatibilidad.
/// </summary>
public class LiquidacionCobrosNoRealizadosDesgloceItemDto
{
    [property: ExcelColumn(Name = "AÑO", Order = 0, Hidden = true)]
    public int? Anio { get; set; }

    [property: ExcelColumn(Name = "ID", Order = 1)]
    public int? Id { get; set; }

    [property: ExcelColumn(Name = "FECHA", Order = 2)]
    public string? Fecha { get; set; }

    [property: ExcelColumn(Name = "CANTIDAD", Order = 3)]
    public int Cantidad { get; set; }
}

/// <summary>
/// Ítem del reporte de componentes de tarifa y primas (join <c>sl_rp_tarifas_plan_producto</c>, componente tarifa, plan detalle por tarifa, cliente plan producto, pago cuota).
/// Los filtros <c>Productos</c> y <c>GrupoProducto</c> del request se aplican como <c>TV.ID_PRODUCTO</c> / <c>TV.ID_GRUPO_PRODUCTO</c> cuando las listas vienen informadas.
/// </summary>
public class TarifaPlanProductoComponentesPrimasItemDto
{
    [property: ExcelColumn(Name = "NOMBRE EMPRESA COMPONENTE", Order = 1)]
    public string? NombreEmpresaComponente { get; set; }

    [property: ExcelColumn(Name = "CMP COMPONENTE TARIFA", Order = 2)]
    public string? CmpComponenteTarifa { get; set; }

    [property: ExcelColumn(Name = "CMP PORCENTAJE", Order = 3)]
    public decimal? CmpPorcentaje { get; set; }

    [property: ExcelColumn(Name = "TOTAL DEBE", Order = 4)]
    public decimal? TotalDebe { get; set; }

    [property: ExcelColumn(Name = "TOTAL HABER", Order = 5)]
    public decimal? TotalHaber { get; set; }

    [property: ExcelColumn(Name = "TOTAL", Order = 6)]
    public decimal? Total { get; set; }

    [property: ExcelColumn(Name = "CMP ES PRINCIPAL", Order = 7)]
    public short? CmpEsPrincipal { get; set; }

    [property: ExcelColumn(Name = "PRIMA TOTAL", Order = 8)]
    public decimal? PrimaTotal { get; set; }

    [property: ExcelColumn(Name = "PRIMA NETA", Order = 9)]
    public decimal? PrimaNeta { get; set; }
}

#endregion

#region DTOs de Respuesta Común

/// <summary>
/// Respuesta genérica para operaciones exitosas
/// </summary>
/// <param name="Mensaje">Mensaje de éxito</param>
/// <param name="Datos">Datos adicionales de la respuesta (opcional)</param>
public record RespuestaExitosaDto(
    string Mensaje,
    object? Datos = null
);

/// <summary>
/// Respuesta genérica para errores
/// </summary>
/// <param name="Mensaje">Mensaje de error principal</param>
/// <param name="Errores">Lista de errores adicionales (opcional)</param>
public record RespuestaErrorDto(
    string Mensaje,
    List<string>? Errores = null
);

#endregion
