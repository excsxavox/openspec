using System.Text.Json;
using System.Text.Json.Serialization;
using Reportes.Aplicacion.Contratos;
using SaludSa.Compartido.Utilities;

namespace Reportes.Aplicacion.DTOs;

#region DTOs Base de Reportes

/// <summary>
/// DTO base para representar un reporte
/// </summary>
/// <param name="Id">Identificador único del reporte</param>
/// <param name="Titulo">Título del reporte</param>
/// <param name="Descripcion">Descripción del reporte</param>
/// <param name="FechaCreacion">Fecha en que se creó el reporte</param>
/// <param name="FechaGeneracion">Fecha en que se generó el reporte (puede ser null si aún no se ha generado)</param>
/// <param name="Estado">Estado actual del reporte</param>
public record ReporteDto(
    Guid Id,
    string Titulo,
    string Descripcion,
    DateTime FechaCreacion,
    DateTime? FechaGeneracion,
    string Estado
);

/// <summary>
/// DTO para crear un nuevo reporte
/// </summary>
/// <param name="Titulo">Título del reporte a crear</param>
/// <param name="Descripcion">Descripción del reporte a crear</param>
public record CrearReporteDto(
    string Titulo,
    string Descripcion
);

#endregion

#region DTOs para Filtros Compartidos

/// <summary>
/// Opciones disponibles para filtro de Sponsors
/// </summary>
/// <param name="Id">Identificador único del sponsor</param>
/// <param name="Codigo">Código del sponsor</param>
/// <param name="Nombre">Nombre del sponsor</param>
public record SponsorFiltroDto(
    string Id,
    string Codigo,
    string Nombre
);

/// <summary>
/// Opciones disponibles para filtro de Tipos de Producto
/// </summary>
/// <param name="Id">Identificador único del tipo de producto</param>
/// <param name="Nombre">Nombre del tipo de producto</param>
public record TipoProductoFiltroDto(
    string Id,
    string Nombre
);

/// <summary>
/// Opciones disponibles para filtro de Productos
/// </summary>
/// <param name="Id">Identificador único del producto</param>
/// <param name="Codigo">Código del producto</param>
/// <param name="Nombre">Nombre del producto</param>
/// <param name="TipoProductoId">Identificador del tipo de producto al que pertenece</param>
public record ProductoFiltroDto(
    string Id,
    string Codigo,
    string Nombre,
    string TipoProductoId
);

/// <summary>
/// Opciones disponibles para filtro de Planes
/// </summary>
/// <param name="Id">Identificador único del plan</param>
/// <param name="Codigo">Código del plan</param>
/// <param name="Nombre">Nombre del plan</param>
/// <param name="ProductoId">Identificador del producto al que pertenece</param>
public record PlanFiltroDto(
    string Id,
    string Codigo,
    string Nombre,
    string ProductoId
);

/// <summary>
/// Opciones disponibles para filtro de Agencias
/// </summary>
/// <param name="Id">Identificador único de la agencia</param>
/// <param name="Codigo">Código de la agencia</param>
/// <param name="Nombre">Nombre de la agencia</param>
/// <param name="Ciudad">Ciudad donde se encuentra la agencia</param>
/// <param name="Provincia">Provincia donde se encuentra la agencia</param>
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
/// <param name="Nombre">Nombre de la ciudad</param>
public record CiudadFiltroDto(
    string Nombre
);

/// <summary>
/// Opciones disponibles para filtro de Provincias
/// </summary>
/// <param name="Nombre">Nombre de la provincia</param>
public record ProvinciaFiltroDto(
    string Nombre
);

/// <summary>
/// Opciones disponibles para filtro de Vendedores
/// </summary>
/// <param name="Id">Identificador único del vendedor</param>
/// <param name="Codigo">Código del vendedor</param>
/// <param name="Nombre">Nombre completo del vendedor</param>
/// <param name="Cargo">Cargo o perfil del vendedor (opcional)</param>
public record VendedorFiltroDto(
    string Id,
    string Codigo,
    string Nombre,
    string? Cargo = null
);

#endregion

#region Reporte de Ventas - DTOs

/// <summary>
/// Request para consultar Reporte de Ventas (solo filtros, sin paginación)
/// La paginación se maneja mediante query parameters en la URL (?pagina=1&tamanoPagina=25)
/// </summary>
public record ReporteVentasConsultaRequest(
    string FechaHasta,  // Obligatorio - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
    string? FechaDesde = null,  // Opcional - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss. Si no se envía o es null, no se aplica filtro de fecha desde
    List<string>? Productos = null,      // Filtro opcional: lista de productos
    List<string>? Planes = null,         // Filtro opcional: lista de planes
    List<string>? Sponsors = null,       // Filtro opcional: lista de sponsors
    List<string>? GrupoProducto = null,  // Filtro opcional: lista de grupos de producto (acepta "grupoProducto" en JSON)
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
/// <summary>
/// Item individual de resultado de Reporte de Ventas
/// </summary>
/// <param name="Sucursal">Nombre de la sucursal o agencia donde se realizó la venta</param>
/// <param name="IdentificacionVendedor">Identificación del vendedor que realizó la venta</param>
/// <param name="NombreVendedor">Nombre completo del vendedor que realizó la venta</param>
/// <param name="IdentificacionTitular">Identificación del titular del contrato</param>
/// <param name="NombreTitular">Nombre completo del titular del contrato</param>
/// <param name="NumeroCertificado">Número de certificado del contrato</param>
/// <param name="FechaPrimerPago">Fecha del primer pago (formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss)</param>
/// <param name="FormaPago">Forma de pago del contrato</param>
/// <param name="TipoDeCuenta">Tipo de cuenta utilizada para el pago</param>
/// <param name="FechaVenta">Fecha en que se realizó la venta (formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss)</param>
/// <param name="TipoVenta">Tipo de venta realizada</param>
/// <param name="Estado">Estado actual del contrato</param>
/// <param name="MontoPago">Monto del pago del contrato</param>
/// <param name="Plan">Nombre del plan de producto</param>
public record ReporteVentasItemDto(
    [property: ExcelColumn(Name = "Sucursal / Agencia", Order = 1)]
    string? Sucursal,

    [property: ExcelColumn(Name = "ID Vendedor", Order = 2)]
    string? IdentificacionVendedor,

    [property: ExcelColumn(Name = "Nombre Vendedor", Order = 3)]
    string? NombreVendedor,

    [property: ExcelColumn(Name = "ID Cliente", Order = 4)]
    string? IdentificacionTitular,

    [property: ExcelColumn(Name = "Nombre Cliente", Order = 5)]
    string? NombreTitular,

    [property: ExcelColumn(Name = "N° Certificado", Order = 6)]
    string? NumeroCertificado,

    [property: ExcelColumn(Name = "Primer Pago", Order = 7)]
    string? FechaPrimerPago,

    [property: ExcelColumn(Name = "Forma Pago", Order = 8)]
    string? FormaPago,

    [property: ExcelColumn(Name = "Cuenta", Order = 9)]
    string? TipoDeCuenta,

    [property: ExcelColumn(Name = "Fecha Venta", Order = 10)]
    string? FechaVenta,

    [property: ExcelColumn(Name = "Tipo de Venta", Order = 11)]
    string? TipoVenta,

    [property: ExcelColumn(Name = "Estado", Order = 12)]
    string? Estado,

    [property: ExcelColumn(Name = "Monto de Pago", Order = 13)]
    decimal? MontoPago,

    [property: ExcelColumn(Name = "Plan", Order = 14)]
    string? Plan
);

/// <summary>
/// Información de paginación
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
/// Request para exportar Reporte de Ventas
/// </summary>
public record ReporteVentasExportarRequest(
    string FechaHasta,  // Obligatorio - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
    string? FechaDesde = null,  // Opcional - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss. Si no se envía o es null, no se aplica filtro de fecha desde
    List<string>? Productos = null,      // Filtro opcional: lista de productos
    List<string>? Planes = null,         // Filtro opcional: lista de planes
    List<string>? Sponsors = null,       // Filtro opcional: lista de sponsors
    List<string>? GrupoProducto = null,  // Filtro opcional: lista de grupos de producto (acepta "grupoProducto" en JSON)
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

            // Solo aceptar "venta" y "cobro" (case-insensitive)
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
/// Request para consultar Reporte Total (solo filtros, sin paginación)
/// La paginación se maneja mediante query parameters en la URL (?pagina=1&tamanoPagina=25)
/// </summary>
public record ReporteTotalConsultaRequest(
    string FechaHasta,  // Obligatorio - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
    TipoFecha TipoFecha,  // Obligatorio - Tipo de fecha para filtrar: FechaVenta (1) o FechaCobro (2)
    string? FechaDesde = null,  // Opcional - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss. Si no se envía o es null, no se aplica filtro de fecha desde
    List<string>? Productos = null,      // Filtro opcional: lista de IDs de productos
    List<string>? Planes = null,         // Filtro opcional: lista de IDs de planes
    List<string>? Sponsors = null,       // Filtro opcional: lista de IDs de sponsors
    List<string>? Vendedores = null     // Filtro opcional: lista de IDs de vendedores
)
{
    /// <summary>
    /// Atrapa cualquier campo adicional enviado en el JSON del request (Filtros Dinámicos - Zonificación)
    /// </summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

/// <summary>
/// Request para exportar Reporte Total
/// </summary>
public record ReporteTotalExportarRequest(
    string FechaHasta,  // Obligatorio - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
    TipoFecha TipoFecha,  // Obligatorio - Tipo de fecha para filtrar: FechaVenta (1) o FechaCobro (2)
    string? FechaDesde = null,  // Opcional - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss. Si no se envía o es null, no se aplica filtro de fecha desde
    List<string>? Productos = null,      // Filtro opcional: lista de IDs de productos
    List<string>? Planes = null,         // Filtro opcional: lista de IDs de planes
    List<string>? Sponsors = null,       // Filtro opcional: lista de IDs de sponsors
    List<string>? Vendedores = null     // Filtro opcional: lista de IDs de vendedores
)
{
    /// <summary>
    /// Atrapa cualquier campo adicional enviado en el JSON del request (Filtros Dinámicos - Zonificación)
    /// </summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

/// <summary>
/// Item individual de resultado de Reporte Total
/// Campos basados en el SQL proporcionado, respetando los nombres de la BDD
/// Las fechas se devuelven formateadas como string: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
/// Los campos de zonificación (region, zona, agencia, etc.) se agregan dinámicamente desde DESCRIPCION_JSON
/// </summary>
public class ReporteTotalItemDto
{
    /// <summary>
    /// Campo JSON con descripciones de atributos dinámicos (región, zona, agencia, etc.) - Solo para procesamiento interno
    /// No se serializa en las respuestas JSON de la API, solo se usa para generar columnas dinámicas en Excel
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string? DescripcionJson { get; set; }

    /// <summary>
    /// Campos dinámicos parseados desde DescripcionJson (región, zona, agencia, etc.)
    /// Se serializa en la respuesta JSON para que el frontend pueda acceder a estos campos
    /// </summary>
    [ExcelColumn(Hidden = true)]
    public Dictionary<string, object>? CamposDinamicos { get; set; }

    // Orden según CSV: TIPO IDENTIFICACIÓN,IDENTIFICACIÓN TITULAR,NOMBRE TITULAR,NUM. CERTIFICADO,NACIONALIDAD TITULAR,FORMA DE PAGO,CAMPOS ZONIFICACIÓN DE SPONSOR,,,IDENTIFICACIÓN VENDEDOR,NOMBRE VENDEDOR,CARGO VENDEDOR,CUOTAS COBRADAS,FECHA COBERTURA DESDE,FECHA REAL PRIMER PAGO,FECHA REAL ÚLTIMO PAGO,FECHA CANCELACIÓN,ESTADO,TIPO DE VENTA,NUM. CITAS,NUM. QUEJAS,FECHA COBERTURA HASTA,MOTIVO CANCELACIÓN,IDENTIFICACIÓN CONTRATANTE,NOMBRE CONTRATANTE,PLAN,FECHA DIGITALIZACIÓN,VALORES DEVUELTOS,ÚLTIMA FECHA DE DEVOLUCIÓN

    // Datos Identificación - Order 0 para que aparezcan antes de columnas dinámicas
    /// <summary>
    /// Tipo de identificación del titular (cédula, pasaporte, etc.)
    /// </summary>
    [property: ExcelColumn(Name = "TIPO IDENTIFICACIÓN", Order = 0)]
    public string? TipoIdentificacion { get; set; }        // CLI.CMP_TIPO_IDENTIFICACION

    /// <summary>
    /// Número de identificación del titular
    /// </summary>
    [property: ExcelColumn(Name = "IDENTIFICACIÓN TITULAR", Order = 0)]
    public string? Identificacion { get; set; }            // CLI.CMP_IDENTIFICACION

    /// <summary>
    /// Nombre completo del titular (nombres y apellidos)
    /// </summary>
    [property: ExcelColumn(Name = "NOMBRE TITULAR", Order = 0)]
    public string? NombresApellidos { get; set; }          // CLI.CMP_NOMBRE_COMPLETO

    /// <summary>
    /// Apellidos del titular (oculto - se usa solo para procesamiento interno)
    /// </summary>
    [property: ExcelColumn(Hidden = true)]
    public string? Apellidos { get; set; }                 // Oculto - se usa solo para procesamiento interno

    /// <summary>
    /// Número de certificado del contrato
    /// </summary>
    [property: ExcelColumn(Name = "NUM. CERTIFICADO", Order = 0)]
    public string? NumeroCertificado { get; set; }         // HECHOS.NUMERO_CERTIFICADO

    /// <summary>
    /// Nacionalidad del titular (país)
    /// </summary>
    [property: ExcelColumn(Name = "NACIONALIDAD TITULAR", Order = 0)]
    public string? Nacionalidad { get; set; }             // CLI.PAIS

    /// <summary>
    /// Forma de pago del contrato (no existe en BD - null)
    /// </summary>
    [property: ExcelColumn(Name = "FORMA DE PAGO", Order = 0)]
    public string? FormaPago { get; set; }                 // No existe en BD - null

    /// <summary>
    /// Tipo de cuenta (desde sl_rp_hechos_contratos_pagos / sl_rp_hechos_contratos).
    /// </summary>
    [property: ExcelColumn(Name = "TIPO CUENTA", Order = 0)]
    public string? TipoCuenta { get; set; }

    // Datos Comerciales - Order 1+ para que aparezcan después de columnas dinámicas (CAMPOS ZONIFICACIÓN DE SPONSOR)
    /// <summary>
    /// Identificación del vendedor que realizó la venta
    /// </summary>
    [property: ExcelColumn(Name = "IDENTIFICACIÓN VENDEDOR", Order = 1)]
    public string? CedulaEjecutivo { get; set; }           // EJE.CMP_IDENTIFICACION_USUARIO

    /// <summary>
    /// Nombre del vendedor que realizó la venta
    /// </summary>
    [property: ExcelColumn(Name = "NOMBRE VENDEDOR", Order = 2)]
    public string? EjecutivoSponsor { get; set; }          // EJE.CMP_NICK_USUARIO

    /// <summary>
    /// Cargo o perfil del vendedor
    /// </summary>
    [property: ExcelColumn(Name = "CARGO VENDEDOR", Order = 3)]
    public string? CargoEjecutivo { get; set; }            // EJE.CMP_PERFIL

    // Métricas Financieras
    /// <summary>
    /// Cantidad de cuotas cobradas del contrato
    /// </summary>
    [property: ExcelColumn(Name = "CUOTAS COBRADAS", Order = 4)]
    public long? CuotasCobradas { get; set; }              // PAGOS.CUOTAS_COBRADAS

    /// <summary>
    /// Cantidad de cuotas devueltas del contrato (oculto)
    /// </summary>
    [property: ExcelColumn(Hidden = true)]
    public long? CuotasDevueltas { get; set; }             // PAGOS.CUOTAS_DEVUELTAS (oculto)

    /// <summary>
    /// Fecha de inicio de cobertura del contrato (formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss)
    /// </summary>
    [property: ExcelColumn(Name = "FECHA COBERTURA DESDE", Order = 5)]
    public string? FechaCoberturaDesde { get; set; }       // HECHOS.FECHA_COBERTURA_DESDE

    /// <summary>
    /// Fecha real del primer pago realizado (formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss)
    /// </summary>
    [property: ExcelColumn(Name = "FECHA REAL PRIMER PAGO", Order = 6)]
    public string? FechaRealPrimerPago { get; set; }       // PAGOS.FECHA_PRIMER_PAGO

    /// <summary>
    /// Fecha real del último pago realizado (formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss)
    /// </summary>
    [property: ExcelColumn(Name = "FECHA REAL ÚLTIMO PAGO", Order = 7)]
    public string? FechaRealUltimoPago { get; set; }       // PAGOS.FECHA_ULTIMO_PAGO

    // Estados y Fechas
    /// <summary>
    /// Fecha de cancelación del contrato, si aplica (formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss)
    /// </summary>
    [property: ExcelColumn(Name = "FECHA CANCELACIÓN", Order = 8)]
    public string? FechaCancelacion { get; set; }          // HECHOS.FECHA_CANCELACION

    /// <summary>
    /// Estado actual del contrato
    /// </summary>
    [property: ExcelColumn(Name = "ESTADO", Order = 9)]
    public string? Estado { get; set; }                     // HECHOS.ESTADO

    /// <summary>
    /// Tipo de venta realizada
    /// </summary>
    [property: ExcelColumn(Name = "TIPO DE VENTA", Order = 10)]
    public string? TipoVenta { get; set; }                  // HECHOS.TIPO_VENTA

    /// <summary>
    /// Número de citas registradas
    /// </summary>
    [property: ExcelColumn(Name = "NUM. CITAS", Order = 11)]
    public long? Citas { get; set; }                        // SERV.NUM_CITAS

    /// <summary>
    /// Número de quejas registradas
    /// </summary>
    [property: ExcelColumn(Name = "NUM. QUEJAS", Order = 12)]
    public long? Quejas { get; set; }                       // SERV.NUM_QUEJAS

    /// <summary>
    /// Fecha de fin de cobertura del contrato (formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss)
    /// </summary>
    [property: ExcelColumn(Name = "FECHA COBERTURA HASTA", Order = 13)]
    public string? FechaCoberturaHasta { get; set; }       // HECHOS.FECHA_COBERTURA_HASTA

    /// <summary>
    /// Motivo de cancelación del contrato, si aplica
    /// </summary>
    [property: ExcelColumn(Name = "MOTIVO CANCELACIÓN", Order = 14)]
    public string? MotivoCancelacion { get; set; }         // HECHOS.MOTIVO_CANCELACION

    // Información Adicional
    /// <summary>
    /// Identificación del contratante (puede ser diferente del titular)
    /// </summary>
    [property: ExcelColumn(Name = "IDENTIFICACIÓN CONTRATANTE", Order = 15)]
    public string? CedulaTitularPagador { get; set; }       // TIT.TITULAR_IDENTIFICACION

    /// <summary>
    /// Nombre completo del contratante (puede ser diferente del titular)
    /// </summary>
    [property: ExcelColumn(Name = "NOMBRE CONTRATANTE", Order = 16)]
    public string? TitularPagador { get; set; }            // TIT.TITULAR_NOMBRE

    /// <summary>
    /// Nombre del grupo de producto
    /// </summary>
    [property: ExcelColumn(Name = "GRUPO DE PRODUCTO", Order = 17)]
    public string? GrupoProducto { get; set; }              // HECHOS.GRUPO_PRODUCTO

    /// <summary>
    /// Nombre del producto
    /// </summary>
    [property: ExcelColumn(Name = "PRODUCTO", Order = 18)]
    public string? Producto { get; set; }                   // HECHOS.PRODUCTO

    /// <summary>
    /// Nombre del plan de producto
    /// </summary>
    [property: ExcelColumn(Name = "PLAN", Order = 19)]
    public string? PlanProducto { get; set; }               // PRO.CMP_PLAN_PRODUCTO

    /// <summary>
    /// Fecha de activación del plan (oculto)
    /// </summary>
    [property: ExcelColumn(Hidden = true)]
    public string? FechaActivacionPlan { get; set; }        // PRO.CMP_FECHA_INICIO_VENTAS (oculto)

    // Otros
    /// <summary>
    /// Fecha en que se digitalizó el contrato (formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss)
    /// </summary>
    [property: ExcelColumn(Name = "FECHA DIGITALIZACIÓN", Order = 20)]
    public string? FechaDigitalizacion { get; set; }        // HECHOS.FECHA_DIGITALIZACION

    /// <summary>
    /// Monto total de valores devueltos
    /// </summary>
    [property: ExcelColumn(Name = "VALORES DEVUELTOS", Order = 21)]
    public decimal? ValoresDevueltos { get; set; }         // DEV.VALORES_DEVUELTOS

    /// <summary>
    /// Última fecha en que se realizó una devolución (formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss)
    /// </summary>
    [property: ExcelColumn(Name = "ÚLTIMA FECHA DE DEVOLUCIÓN", Order = 22)]
    public string? UltimaFechaDevolucion { get; set; }      // DEV.ULTIMA_FECHA_DEVOLUCION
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
/// Request para consultar Reporte de Cancelaciones (solo filtros, sin paginación)
/// La paginación se maneja mediante query parameters en la URL (?pagina=1&tamanoPagina=25)
/// </summary>
public record ReporteCancelacionesConsultaRequest(
    string FechaHasta,  // Obligatorio - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
    string? FechaDesde = null,  // Opcional - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss. Si no se envía o es null, no se aplica filtro de fecha desde
    List<string>? GruposProducto = null,  // Filtro opcional: lista de grupos de producto
    List<string>? Productos = null,       // Filtro opcional: lista de productos
    List<string>? Planes = null,          // Filtro opcional: lista de planes
    List<string>? Sponsors = null,        // Filtro opcional: lista de sponsors (IDs)
    List<string>? Vendedores = null,     // Filtro opcional: lista de vendedores (IDs)
    int? TipoCancelacion = null,         // 1=Automáticas, 2=Retenidas, null=Consolidado (filtra por ID_TIPO_CANCELACION)
    TipoReporteCancelaciones? TipoReporte = null  // Filtra por ESTADO: Consolidado (todos), Retenido, Cancelado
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
/// Los campos de zonificación (region, zona, agencia, etc.) se agregan dinámicamente desde DESCRIPCION_JSON
/// </summary>
public class ReporteCancelacionesItemDto
{
    // Orden según requerimiento funcional: RESPONSABLE CANCELACIÓN, SPONSOR, GRUPO PRODUCTO, PRODUCTO, PLAN, NUM. CERTIFICADO, etc.
    // Los nombres de columnas siguen el formato "NOMBRE EN REPORTES ACTUALES (Referencia)" del requerimiento
    // IMPORTANTE: Order = 0 para propiedades que van ANTES de columnas dinámicas, Order > 0 para propiedades que van DESPUÉS

    [property: ExcelColumn(Name = "RESPONSABLE CANCELACIÓN", Order = 0)]
    public string? ResponsableCancelacion { get; set; }      // 1. RESPONSABLE CANCELACIÓN

    [property: ExcelColumn(Name = "SPONSOR", Order = 0)]
    public string? Sponsor { get; set; }                      // 2. SPONSOR

    [property: ExcelColumn(Name = "GRUPO PRODUCTO", Order = 0)]
    public string? CmpNombreGrupoProducto { get; set; }      // 3. GRUPO PRODUCTO

    /// <summary>
    /// Nombre del producto
    /// </summary>
    [property: ExcelColumn(Name = "PRODUCTO", Order = 0)]
    public string? CmpProducto { get; set; }                  // 4. PRODUCTO

    /// <summary>
    /// Nombre del plan de producto
    /// </summary>
    [property: ExcelColumn(Name = "PLAN", Order = 0)]
    public string? CmpPlanProducto { get; set; }              // 5. PLAN

    /// <summary>
    /// ID del plan de producto (solo para resolver nombre cuando CmpPlanProducto viene vacío; no se exporta ni se serializa).
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    [ExcelColumn(Hidden = true)]
    public int? IdPlanProducto { get; set; }

    [property: ExcelColumn(Name = "NUM. CERTIFICADO", Order = 0)]
    public string? NumeroCertificado { get; set; }            // 6. NUM. CERTIFICADO

    [property: ExcelColumn(Name = "IDENTIFICACIÓN TITULAR", Order = 0)]
    public string? IdentificacionTitular { get; set; }        // 7. IDENTIFICACIÓN TITULAR

    [property: ExcelColumn(Name = "NOMBRE TITULAR", Order = 0)]
    public string? NombreTitular { get; set; }                // 8. NOMBRE TITULAR

    /// <summary>
    /// Fecha en que se realizó la venta del contrato (formato: dd/MM/yyyy HH:mm:ss)
    /// </summary>
    [property: ExcelColumn(Name = "FECHA VENTA", Order = 0)]
    public string? FechaVenta { get; set; }                   // 9. FECHA VENTA (Formato: dd/MM/yyyy HH:mm:ss)

    /// <summary>
    /// Cantidad de cuotas cobradas antes de la cancelación
    /// </summary>
    [property: ExcelColumn(Name = "CUOTAS COBRADAS", Order = 0)]
    public long? CuotasCobradas { get; set; }                  // 10. CUOTAS COBRADAS

    [property: ExcelColumn(Name = "IDENTIFICACIÓN VENDEDOR", Order = 0)]
    public string? IdentificacionVendedor { get; set; }       // 11. IDENTIFICACIÓN VENDEDOR

    [property: ExcelColumn(Name = "NOMBRE VENDEDOR", Order = 0)]
    public string? NombreVendedor { get; set; }               // 12. NOMBRE VENDEDOR

    // Nota: Las columnas de zonificación (REGION, ZONA, AGENCIA, etc.) se agregan dinámicamente desde DESCRIPCION_JSON
    // después de NOMBRE VENDEDOR (Order = 0) y antes de ESTADO (Order = 1)
    // El nombre de estas columnas dinámicas se mantiene según el nombre de la clave en el JSON

    /// <summary>
    /// Estado actual del contrato cancelado
    /// </summary>
    [property: ExcelColumn(Name = "ESTADO", Order = 1)]
    public string? Estado { get; set; }                        // 14. ESTADO

    /// <summary>
    /// Fecha de registro de la cancelación (formato: dd/MM/yyyy HH:mm:ss)
    /// </summary>
    [property: ExcelColumn(Name = "FECHA REGISTRO", Order = 2)]
    public string? FechaRegistro { get; set; }                 // 15. FECHA REGISTRO (Formato: dd/MM/yyyy HH:mm:ss)

    /// <summary>
    /// Motivo de la cancelación del contrato
    /// </summary>
    [property: ExcelColumn(Name = "MOTIVO CANCELACIÓN", Order = 3)]
    public string? MotivoCancelacion { get; set; }             // 16. MOTIVO CANCELACIÓN

    [property: ExcelColumn(Name = "OBSERVACIONES", Order = 4)]
    public string? Observaciones { get; set; }                 // 17. OBSERVACIONES

    /// <summary>
    /// Canal por el cual se realizó la cancelación
    /// </summary>
    [property: ExcelColumn(Name = "CANAL", Order = 5)]
    public string? Canal { get; set; }                          // 18. CANAL

    /// <summary>
    /// Campo JSON con descripciones de atributos dinámicos (región, zona, agencia, etc.) - Solo para procesamiento interno
    /// No se serializa en las respuestas JSON de la API, solo se usa para generar columnas dinámicas en Excel
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    [ExcelColumn(Hidden = true)]
    public string? DescripcionJson { get; set; }
}

/// <summary>
/// Request para exportar Reporte de Cancelaciones
/// </summary>
public record ReporteCancelacionesExportarRequest(
    string FechaHasta,  // Obligatorio - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
    string? FechaDesde = null,  // Opcional - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss. Si no se envía o es null, no se aplica filtro de fecha desde
    List<string>? GruposProducto = null,  // Filtro opcional: lista de grupos de producto
    List<string>? Productos = null,       // Filtro opcional: lista de productos
    List<string>? Planes = null,          // Filtro opcional: lista de planes
    List<string>? Sponsors = null,        // Filtro opcional: lista de sponsors (IDs)
    List<string>? Vendedores = null,      // Filtro opcional: lista de vendedores (IDs)
    int? TipoCancelacion = null,         // 1=Automáticas, 2=Retenidas, null=Consolidado (filtra por ID_TIPO_CANCELACION)
    TipoReporteCancelaciones? TipoReporte = null  // Filtra por ESTADO: Consolidado (todos), Retenido, Cancelado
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
    string FechaHasta,  // Obligatorio - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
    string? FechaDesde = null,  // Opcional - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss. Si no se envía o es null, no se aplica filtro de fecha desde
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
/// Los campos de zonificación (region, zona, agencia, etc.) se agregan dinámicamente desde DESCRIPCION_JSON
/// </summary>
public class ReporteVentasDesempenoItemDto
{
    /// <summary>
    /// Campo JSON con descripciones de atributos dinámicos (región, zona, agencia, etc.) - Solo para procesamiento interno
    /// No se serializa en las respuestas JSON de la API, solo se usa para generar columnas dinámicas en Excel
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string? DescripcionJson { get; set; }

    /// <summary>
    /// Campos dinámicos parseados desde DescripcionJson (región, zona, agencia, etc.)
    /// Se serializa en la respuesta JSON para que el frontend pueda acceder a estos campos
    /// </summary>
    [ExcelColumn(Hidden = true)]
    public Dictionary<string, object>? CamposDinamicos { get; set; }

    /// <summary>
    /// Identificación del vendedor
    /// </summary>
    [property: ExcelColumn(Name = "Identificación Vendedor", Order = 1)]
    public string? IdentificacionVendedor { get; set; }

    /// <summary>
    /// Nombre completo del vendedor
    /// </summary>
    [property: ExcelColumn(Name = "Nombre Vendedor", Order = 2)]
    public string? NombreVendedor { get; set; }

    /// <summary>
    /// Perfil o cargo del vendedor
    /// </summary>
    [property: ExcelColumn(Name = "Perfil", Order = 3)]
    public string? CargoVendedor { get; set; }

    /// <summary>
    /// Cantidad de contratos vendidos por el vendedor
    /// </summary>
    [property: ExcelColumn(Name = "Vendidos", Order = 4)]
    public int Vendidos { get; set; }

    /// <summary>
    /// Cantidad de contratos cobrados por el vendedor
    /// </summary>
    [property: ExcelColumn(Name = "Cobrados", Order = 5)]
    public int Cobrados { get; set; }

    /// <summary>
    /// Cantidad de contratos no cobrados por el vendedor
    /// </summary>
    [property: ExcelColumn(Name = "No Cobrados", Order = 6)]
    public int NoCobrados { get; set; }

    /// <summary>
    /// Cantidad de contratos anulados por el vendedor
    /// </summary>
    [property: ExcelColumn(Name = "Anulados", Order = 7)]
    public int Anulados { get; set; }

    /// <summary>
    /// Cantidad de cobros de periodos anteriores realizados por el vendedor
    /// </summary>
    [property: ExcelColumn(Name = "Cobros Per. Ant.", Order = 8)]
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
    string FechaHasta,  // Obligatorio - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
    string? FechaDesde = null,  // Opcional - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss. Si no se envía o es null, no se aplica filtro de fecha desde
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
/// Request para consultar Reporte de Cuotas Cobradas
/// </summary>
public record ReporteCuotasCobradasConsultaRequest(
    string FechaHasta,
    string? FechaDesde = null,  // Opcional - Si no se envía o es null, no se aplica filtro de fecha desde
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Zonificaciones = null
)
{
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

/// <summary>
/// Item individual de resultado de Reporte de Cuotas Cobradas
/// Los campos de zonificación (region, zona, agencia, etc.) se agregan dinámicamente desde DESCRIPCION_JSON
/// </summary>
public class ReporteCuotasCobradasItemDto
{
    [System.Text.Json.Serialization.JsonIgnore]
    [ExcelColumn(Hidden = true)]
    public string? DescripcionJson { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    [ExcelColumn(Hidden = true)]
    public string? ZonificacionSponsor { get; set; }        // ZONIFICACIÓN SEGÚN SPONSOR (concatenado desde DESCRIPCION_JSON) - Oculto de la serialización, solo campos separados se envían
    [property: ExcelColumn(Name = "FECHA_VENTA", Order = 0)]
    public string? FechaVenta { get; set; }

    [property: ExcelColumn(Name = "IDENTIFICACION_TITULAR", Order = 0)]
    public string? IdentificacionTitular { get; set; }

    [property: ExcelColumn(Name = "NOMBRE_TITULAR", Order = 0)]
    public string? NombreTitular { get; set; }

    // (AQUÍ IRÁN LOS CAMPOS DINÁMICOS DE ZONIFICACIÓN: Región, Zona, Agencia, etc. que tienen Order = 0 internamente también)

    [property: ExcelColumn(Name = "ID_VENDEDOR", Order = 1)]
    public string? IdentificacionVendedor { get; set; }

    [property: ExcelColumn(Name = "NOMBRE_VENDEDOR", Order = 2)]
    public string? NombreVendedor { get; set; }

    [property: ExcelColumn(Name = "CUOTAS_COBRADAS", Order = 3)]
    public long? CuotasCobradas { get; set; }

    [property: ExcelColumn(Name = "FECHA_DESDE", Order = 4)]
    public string? FechaCoberturaDesde { get; set; }

    [property: ExcelColumn(Name = "FECHA_REAL_ULTIMO_PAGO", Order = 5)]
    public string? FechaRealUltimoPago { get; set; }

    [property: ExcelColumn(Name = "ESTADO", Order = 6)]
    public string? Estado { get; set; }

    [property: ExcelColumn(Name = "MOTIVO_CANCELACION", Order = 7)]
    public string? MotivoCancelacion { get; set; }

    [property: ExcelColumn(Name = "IDENTIFICACION_CONTRATANTE", Order = 8)]
    public string? IdentificacionContratante { get; set; }

    [property: ExcelColumn(Name = "NOMBRE_CONTRATANTE", Order = 9)]
    public string? NombreContratante { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? FechaCoberturaHasta { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? FechaPrimerPago { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public long? NumCitas { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? Producto { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? Plan { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? GrupoProducto { get; set; }

    /// <summary>
    /// Captura campos dinámicos de zonificación parseados desde DESCRIPCION_JSON
    /// (region, zona, agencia, sucursal, provincia, ciudad, etc.)
    /// </summary>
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
    string? FechaDesde = null,  // Opcional - Si no se envía o es null, no se aplica filtro de fecha desde
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Zonificaciones = null
)
{
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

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
/// Filtros comunes para consulta y exportación del Reporte de Detalle de Pagos.
/// </summary>
/// <param name="FechaHasta">Fecha hasta (obligatoria). Filtro por FECHA_EFECTIVA_PAGO.</param>
/// <param name="FechaDesde">Fecha desde (opcional). Si no se envía, no se aplica filtro desde.</param>
/// <param name="TipoReporte">Código del tipo de reporte: DETALLE_PAGOS_GRUPALES o DETALLE_PAGO_POR_PRODUCTO.</param>
/// <param name="Sponsors">Lista de IDs de sponsor para filtrar.</param>
/// <param name="Perfiles">Lista de IDs de perfil (opcional).</param>
/// <param name="NombreUsuario">Lista de nombres/IDs de usuario (opcional).</param>
/// <param name="SeleccionadoTodos">Indicadores de "seleccionar todos" (opcional).</param>
/// <param name="Zona">Lista de IDs de zona para filtro por zonificación (ID_JSON).</param>
/// <param name="Sucursal">Lista de IDs de sucursal para filtro por zonificación (ID_JSON).</param>
/// <param name="Agencia">Lista de IDs de agencia para filtro por zonificación (ID_JSON).</param>
/// <param name="GruposProducto">Lista de IDs de grupo de producto (opcional).</param>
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
    List<string>? GruposProducto = null
)
{
    /// <summary>Filtros adicionales dinámicos (zonificación u otros). Claves: region, zona, sucursal, agencia, etc.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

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
    List<string>? GruposProducto = null
) : ReporteDetallePagosFiltrosRequest(FechaHasta, FechaDesde, TipoReporte, Sponsors, Perfiles, NombreUsuario, SeleccionadoTodos, Zona, Sucursal, Agencia, GruposProducto);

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
    List<string>? GruposProducto = null
) : ReporteDetallePagosFiltrosRequest(FechaHasta, FechaDesde, TipoReporte, Sponsors, Perfiles, NombreUsuario, SeleccionadoTodos, Zona, Sucursal, Agencia, GruposProducto);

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
/// Item individual del Reporte de Detalle de Pagos (tabla sl_rp_detalle_pagos).
/// </summary>
public class ReporteDetallePagosItemDto
{
    [property: ExcelColumn(Name = "ID_PAGO_CUOTA", Order = 1)]
    public int? IdPagoCuota { get; set; }

    [property: ExcelColumn(Name = "ID_CLIENTE_PLAN_PRODUCTO", Order = 2)]
    public int? IdClientePlanProducto { get; set; }

    [property: ExcelColumn(Name = "NUMERO_CERTIFICADO", Order = 3)]
    public string? NumeroCertificado { get; set; }

    [property: ExcelColumn(Name = "NUMERO_IDENTIFICACION", Order = 4)]
    public string? NumeroIdentificacion { get; set; }

    [property: ExcelColumn(Name = "NOMBRES_TITULAR", Order = 5)]
    public string? NombresTitular { get; set; }

    [property: ExcelColumn(Name = "PRODUCTO", Order = 6)]
    public string? Producto { get; set; }

    [property: ExcelColumn(Name = "PLAN", Order = 7)]
    public string? Plan { get; set; }

    [property: ExcelColumn(Name = "PRIMA_TOTAL", Order = 8)]
    public decimal? PrimaTotal { get; set; }

    [property: ExcelColumn(Name = "PRIMA_NETA", Order = 9)]
    public decimal? PrimaNeta { get; set; }

    [property: ExcelColumn(Name = "FECHA_EFECTIVA_PAGO", Order = 10)]
    public string? FechaEfectivaPago { get; set; }

    [property: ExcelColumn(Name = "FECHA_A_PAGAR", Order = 11)]
    public string? FechaAPagar { get; set; }

    [property: ExcelColumn(Name = "SPONSOR", Order = 12)]
    public string? Sponsor { get; set; }

    [property: ExcelColumn(Name = "PERIODO", Order = 13)]
    public int? Periodo { get; set; }

    [property: ExcelColumn(Name = "ANIO_PAGO", Order = 14)]
    public int? AnioPago { get; set; }

    [property: ExcelColumn(Name = "MES_PAGO", Order = 15)]
    public int? MesPago { get; set; }

    public int? IdPlanProducto { get; set; }
    public int? IdProducto { get; set; }
    public short? IdSponsor { get; set; }
    public string? NumeroPoliza { get; set; }
    public string? TipoIdentificacion { get; set; }
    public string? TipoCuenta { get; set; }
    public decimal? CobroTarjeta { get; set; }
    public string? IdJson { get; set; }
    public string? FechaAnioMes { get; set; }
    public string? FechaCarga { get; set; }
    public string? Sponsor2 { get; set; }
    public short? IdSucursal { get; set; }
    public string? FechaCobertura { get; set; }
    public string? FechaRealPrimerPago { get; set; }
    public string? FechaProceso { get; set; }
    public short? IdGrupoProducto { get; set; }
    public string? GrupoProducto { get; set; }
    public decimal? ImpuestoRetenido { get; set; }
    public short? IdEstadoDePago { get; set; }
}

/// <summary>
/// Totales agregados del Reporte de Detalle de Pagos (respuesta del endpoint de totales).
/// </summary>
public class ReporteDetallePagosTotalesDto
{
    /// <summary>Total de registros (filas del detalle).</summary>
    public int TotalRegistros { get; set; }

    /// <summary>Cantidad de cobros en el período.</summary>
    public int TotalCobrosPeriodoCantidad { get; set; }

    /// <summary>Valor total de cobros en el período.</summary>
    public decimal TotalCobrosPeriodoValor { get; set; }

    /// <summary>Cantidad de cobros por cuentas.</summary>
    public int TotalCobrosCuentasCantidad { get; set; }

    /// <summary>Valor total de cobros por cuentas.</summary>
    public decimal TotalCobrosCuentasValor { get; set; }

    /// <summary>Cantidad de cobros por tarjetas.</summary>
    public int TotalCobrosTarjetasCantidad { get; set; }

    /// <summary>Valor total de cobros por tarjetas.</summary>
    public decimal TotalCobrosTarjetasValor { get; set; }

    /// <summary>Cantidad de registros con impuesto (informativo).</summary>
    public int TotalImpuestosCantidad { get; set; }

    /// <summary>Valor total de impuestos retenidos.</summary>
    public decimal TotalImpuestosValor { get; set; }

    /// <summary>Prima total por tarjetas (suma de COBRO_TARJETA).</summary>
    public decimal PrimaTotalTarjetasValor { get; set; }

    /// <summary>Cantidad de devoluciones (reservado para uso futuro).</summary>
    public int TotalDevolucionesCantidad { get; set; }

    /// <summary>Valor total de devoluciones (reservado para uso futuro).</summary>
    public decimal TotalDevolucionesValor { get; set; }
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
/// Request unificado para consultar cualquier tipo de reporte de alertas
/// El tipo de reporte se especifica mediante el campo TipoReporte
/// </summary>
public record ReporteAlertasConsultaUnificadoRequest(
    TipoReporteAlertas TipoReporte,
    string FechaHasta,
    string? FechaDesde = null,  // Opcional - Si no se envía o es null, no se aplica filtro de fecha desde
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Vendedores = null
)
{
    /// <summary>
    /// Atrapa cualquier campo adicional enviado en el JSON del request (Filtros Dinámicos - Zonificación)
    /// </summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

/// <summary>
/// Request unificado para exportar cualquier tipo de reporte de alertas
/// El tipo de reporte se especifica mediante el campo TipoReporte
/// </summary>
public record ReporteAlertasExportarUnificadoRequest(
    TipoReporteAlertas TipoReporte,
    string FechaHasta,
    string? FechaDesde = null,  // Opcional - Si no se envía o es null, no se aplica filtro de fecha desde
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Vendedores = null
)
{
    /// <summary>
    /// Atrapa cualquier campo adicional enviado en el JSON del request (Filtros Dinámicos - Zonificación)
    /// </summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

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

#region Sub-reporte: Re-ventas

/// <summary>
/// Request para consultar el sub-reporte de Re-ventas
/// El tipo de reporte se especifica mediante el campo tipoReporte usando los códigos del catálogo.
/// Códigos válidos: "REVENTAS" o nombres descriptivos como "Re-ventas"
/// </summary>
public record ReporteAlertasReventasConsultaRequest(
    [property: JsonPropertyName("tipoReporte")]
    TipoReporteAlertas TipoReporte,  // Obligatorio - Identifica el tipo de reporte: TipoReporteAlertas.Reventas
    string FechaHasta,
    string? FechaDesde = null,  // Opcional - Si no se envía o es null, no se aplica filtro de fecha desde
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null
)
{
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

/// <summary>
/// Item del sub-reporte de Re-ventas
/// Los campos de zonificación (region, zona, agencia, sucursal, etc.) se agregan dinámicamente desde DESCRIPCION_JSON
/// </summary>
public class ReporteAlertasReventasItemDto
{
    [ExcelColumn(Hidden = true)]
    public string? ZonificacionSponsor { get; set; }        // ZONIFICACIÓN SEGÚN SPONSOR (concatenado desde DESCRIPCION_JSON)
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

    /// <summary>
    /// Sucursal (desde la tabla sl_rp_alertas_ventas_repetidas).
    /// </summary>
    [ExcelColumn(Name = "Sucursal", Order = 0)]
    public string? Sucursal { get; set; }

    public string? Estado { get; set; }

    /// <summary>
    /// Captura campos dinámicos de zonificación parseados desde DESCRIPCION_JSON
    /// (region, zona, agencia, sucursal, provincia, ciudad, etc.)
    /// </summary>
    [JsonExtensionData]
    [ExcelColumn(Hidden = true)]
    public Dictionary<string, object>? CamposDinamicos { get; set; }
}

/// <summary>
/// Request para exportar el sub-reporte de Re-ventas
/// El tipo de reporte se especifica mediante el campo tipoReporte usando los códigos del catálogo.
/// Códigos válidos: "REVENTAS" o nombres descriptivos como "Re-ventas"
/// </summary>
public record ReporteAlertasReventasExportarRequest(
    [property: JsonPropertyName("tipoReporte")]
    TipoReporteAlertas TipoReporte,  // Obligatorio - Identifica el tipo de reporte: TipoReporteAlertas.Reventas
    string FechaHasta,
    string? FechaDesde = null,  // Opcional - Si no se envía o es null, no se aplica filtro de fecha desde
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null
)
{
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

#endregion

#region Sub-reporte: Cancelaciones Cuota 0 y 1

/// <summary>
/// Request para consultar el sub-reporte de Cancelaciones Cuota 0 y 1
/// </summary>
public record ReporteAlertasCancelacionesCuota01ConsultaRequest(
    [property: JsonPropertyName("tipoReporte")]
    TipoReporteAlertas TipoReporte,  // Obligatorio - Identifica el tipo de reporte: TipoReporteAlertas.CancelacionesCuota01
    string FechaHasta,
    string? FechaDesde = null,  // Opcional - Si no se envía o es null, no se aplica filtro de fecha desde
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null
)
{
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

/// <summary>
/// Item del sub-reporte de Cancelaciones Cuota 0 y 1
/// Los campos de zonificación (region, zona, agencia, sucursal, etc.) se agregan dinámicamente desde DESCRIPCION_JSON
/// </summary>
public class ReporteAlertasCancelacionesCuota01ItemDto
{
    [ExcelColumn(Hidden = true)]
    public string? ZonificacionSponsor { get; set; }        // ZONIFICACIÓN SEGÚN SPONSOR (concatenado desde DESCRIPCION_JSON)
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

    /// <summary>
    /// Sucursal (desde la tabla sl_rp_alertas_cancelaciones_cuotas).
    /// </summary>
    [ExcelColumn(Name = "Sucursal", Order = 0)]
    public string? Sucursal { get; set; }

    public string? Estado { get; set; }

    /// <summary>
    /// Captura campos dinámicos de zonificación parseados desde DESCRIPCION_JSON
    /// (region, zona, agencia, sucursal, provincia, ciudad, etc.)
    /// </summary>
    [JsonExtensionData]
    [ExcelColumn(Hidden = true)]
    public Dictionary<string, object>? CamposDinamicos { get; set; }
}

/// <summary>
/// Request para exportar el sub-reporte de Cancelaciones Cuota 0 y 1
/// </summary>
public record ReporteAlertasCancelacionesCuota01ExportarRequest(
    [property: JsonPropertyName("tipoReporte")]
    TipoReporteAlertas TipoReporte,  // Obligatorio - Identifica el tipo de reporte: TipoReporteAlertas.CancelacionesCuota01
    string FechaHasta,
    string? FechaDesde = null,  // Opcional - Si no se envía o es null, no se aplica filtro de fecha desde
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null
)
{
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

#endregion

#region Sub-reporte: Cancelaciones por Vendedor

/// <summary>
/// Request para consultar el sub-reporte de Cancelaciones por Vendedor
/// </summary>
public record ReporteAlertasCancelacionesVendedorConsultaRequest(
    [property: JsonPropertyName("tipoReporte")]
    TipoReporteAlertas TipoReporte,  // Obligatorio - Identifica el tipo de reporte: TipoReporteAlertas.CancelacionesVendedor
    string FechaHasta,
    string? FechaDesde = null,  // Opcional - Si no se envía o es null, no se aplica filtro de fecha desde
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Vendedores = null
)
{
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

/// <summary>
/// Item del sub-reporte de Cancelaciones por Vendedor
/// Los campos de zonificación (region, zona, agencia, sucursal, etc.) se agregan dinámicamente desde DESCRIPCION_JSON
/// </summary>
public class ReporteAlertasCancelacionesVendedorItemDto
{
    [ExcelColumn(Hidden = true)]
    public string? ZonificacionSponsor { get; set; }        // ZONIFICACIÓN SEGÚN SPONSOR (concatenado desde DESCRIPCION_JSON)
    public string? GrupoProducto { get; set; }

    /// <summary>
    /// Producto. Se incluye en consulta y Excel aunque el origen no lo tenga; puede venir vacío.
    /// </summary>
    public string? Producto { get; set; }

    public string? Plan { get; set; }
    public string? IdentificacionVendedor { get; set; }
    public string? NombreVendedor { get; set; }
    public string? Sucursal { get; set; }
    public int NumVentas { get; set; }
    /// <summary>
    /// Número de cancelaciones con 0 a 2 cuotas pagadas.
    /// </summary>
    [ExcelColumn(Name = "NUM. CANCELACIONES CON 0 A 2 CUOTAS PAGADAS")]
    public int CancelacionesCuota02 { get; set; }

    /// <summary>
    /// Porcentaje de cancelaciones con 0 a 2 cuotas pagadas.
    /// </summary>
    [ExcelColumn(Name = "% CANCELACIONES CON 0 A 2 CUOTAS PAGADAS")]
    public decimal PorcentajeCancelacionesCuota02 { get; set; }

    /// <summary>
    /// Número de cancelaciones con 3 o más cuotas pagadas.
    /// </summary>
    [ExcelColumn(Name = "NUM. CANCELACIONES CON 3 O MÁS CUOTAS PAGADAS")]
    public int CancelacionesCuota3Mas { get; set; }

    /// <summary>
    /// Porcentaje de cancelaciones con 3 o más cuotas pagadas.
    /// </summary>
    [ExcelColumn(Name = "% CANCELACIONES CON 3 O MÁS CUOTAS PAGADAS")]
    public decimal PorcentajeCancelacionesCuota3Mas { get; set; }

    /// <summary>
    /// Captura campos dinámicos de zonificación parseados desde DESCRIPCION_JSON
    /// (region, zona, agencia, sucursal, provincia, ciudad, etc.)
    /// </summary>
    [JsonExtensionData]
    [ExcelColumn(Hidden = true)]
    public Dictionary<string, object>? CamposDinamicos { get; set; }
}

/// <summary>
/// Request para exportar el sub-reporte de Cancelaciones por Vendedor
/// </summary>
public record ReporteAlertasCancelacionesVendedorExportarRequest(
    [property: JsonPropertyName("tipoReporte")]
    TipoReporteAlertas TipoReporte,  // Obligatorio - Identifica el tipo de reporte: TipoReporteAlertas.CancelacionesVendedor
    string FechaHasta,
    string? FechaDesde = null,  // Opcional - Si no se envía o es null, no se aplica filtro de fecha desde
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Vendedores = null
)
{
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

#endregion

#region Sub-reporte: Devoluciones

/// <summary>
/// Request para consultar el sub-reporte de Devoluciones
/// </summary>
public record ReporteAlertasDevolucionesConsultaRequest(
    [property: JsonPropertyName("tipoReporte")]
    TipoReporteAlertas TipoReporte,  // Obligatorio - Identifica el tipo de reporte: TipoReporteAlertas.Devoluciones
    string FechaHasta,
    string? FechaDesde = null,  // Opcional - Si no se envía o es null, no se aplica filtro de fecha desde
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null
)
{
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

/// <summary>
/// Item del sub-reporte de Devoluciones
/// Los campos de zonificación (region, zona, agencia, sucursal, etc.) se agregan dinámicamente desde DESCRIPCION_JSON
/// </summary>
public class ReporteAlertasDevolucionesItemDto
{
    [ExcelColumn(Hidden = true)]
    public string? ZonificacionSponsor { get; set; }        // ZONIFICACIÓN SEGÚN SPONSOR (concatenado desde DESCRIPCION_JSON)
    public string? IdentificacionTitular { get; set; }
    public string? NombreTitular { get; set; }
    public decimal ValoresDevueltos { get; set; }
    public string? Estado { get; set; }
    public string? FechaCancelacion { get; set; }
    public string? IdentificacionVendedor { get; set; }
    public string? NombreVendedor { get; set; }
    /// <summary>
    /// Sucursal (desde la tabla sl_rp_alertas_devoluciones).
    /// </summary>
    public string? Sucursal { get; set; }
    public string? FechaUltimaDevolucion { get; set; }

    /// <summary>
    /// Captura campos dinámicos de zonificación parseados desde DESCRIPCION_JSON
    /// (region, zona, agencia, sucursal, provincia, ciudad, etc.)
    /// </summary>
    [JsonExtensionData]
    [ExcelColumn(Hidden = true)]
    public Dictionary<string, object>? CamposDinamicos { get; set; }
}

/// <summary>
/// Request para exportar el sub-reporte de Devoluciones
/// </summary>
public record ReporteAlertasDevolucionesExportarRequest(
    [property: JsonPropertyName("tipoReporte")]
    TipoReporteAlertas TipoReporte,  // Obligatorio - Identifica el tipo de reporte: TipoReporteAlertas.Devoluciones
    string FechaHasta,
    string? FechaDesde = null,  // Opcional - Si no se envía o es null, no se aplica filtro de fecha desde
    List<string>? Sponsors = null,
    List<string>? GruposProducto = null,
    List<string>? Productos = null,
    List<string>? Planes = null
)
{
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

#endregion

#region Reporte de Movimiento de Agencias - DTOs

/// <summary>
/// Request para consultar Reporte de Movimiento de Agencias (solo filtros, sin paginación)
/// La paginación se maneja mediante query parameters en la URL (?pagina=1&tamanoPagina=25)
/// </summary>
public record ReporteMovimientoAgenciasConsultaRequest(
    string FechaHasta,              // Obligatorio - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
    List<string>? Sponsors = null,  // Opcional (para poder recibir vacío cuando es "Todos")
    string? FechaDesde = null,              // Opcional - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss. Si no se envía o es null, no se aplica filtro de fecha desde
    List<string>? Perfiles = null,  // Opcional (default "Todos")
    List<string>? NombreUsuario = null    // Opcional (búsqueda de texto)
)
{
    /// <summary>
    /// Atrapa cualquier campo adicional enviado en el JSON del request (Filtros Dinámicos - Zonificación)
    /// </summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

/// <summary>
/// Item individual de resultado de Reporte de Movimiento de Agencias
/// Contiene los campos obligatorios del reporte
/// </summary>
public class ReporteMovimientoAgenciasItemDto
{
    [ExcelColumn(Name = "PERFIL", Order = 1)]
    public string? Perfil { get; set; }

    [ExcelColumn(Name = "IDENTIFICACION VENDEDOR", Order = 2)]
    public string? IdentificacionVendedor { get; set; }

    [ExcelColumn(Name = "NOMBRE EJECUTIVO", Order = 3)]
    public string? NombreVendedor { get; set; }

    [ExcelColumn(Name = "SUCURSAL", Order = 4)]
    public string? Sucursal { get; set; }

    [ExcelColumn(Name = "DIAS EN SUCURSAL", Order = 5)]
    public string? DiasEnSucursal { get; set; }  // Formato: "20 DÍAS"

    [ExcelColumn(Name = "FECHAS DE SUCURSAL", Order = 6)] // Formato: "Del: 01/12/2025 al: 20/12/2025"
    public string? FechasEnSucursal { get; set; }

    /// <summary>
    /// Captura campos dinámicos de zonificación parseados desde DESCRIPCION_JSON
    /// (region, zona, agencia, sucursal, provincia, ciudad, etc.)
    /// </summary>
    [JsonExtensionData]
    [ExcelColumn(Hidden = true)]
    public Dictionary<string, object>? CamposDinamicos { get; set; }
}

/// <summary>
/// Request para exportar Reporte de Movimiento de Agencias
/// </summary>
public record ReporteMovimientoAgenciasExportarRequest(
    string FechaHasta,              // Obligatorio - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
    List<string>? Sponsors = null,  // Opcional (para poder recibir vacío cuando es "Todos")
    string? FechaDesde = null,              // Opcional - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss. Si no se envía o es null, no se aplica filtro de fecha desde
    List<string>? Perfiles = null,  // Opcional (default "Todos")
    List<string>? NombreUsuario = null    // Opcional (búsqueda de texto)
)
{
    /// <summary>
    /// Atrapa cualquier campo adicional enviado en el JSON del request (Filtros Dinámicos - Zonificación)
    /// </summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

#endregion

#region Reporte de Siniestros - DTOs

/// <summary>
/// Request para consultar Reporte de Siniestros (solo filtros, sin paginación)
/// La paginación se maneja mediante query parameters en la URL (?pagina=1&tamanoPagina=25)
/// </summary>
public record ReporteSiniestrosConsultaRequest(
    string? FechaHasta = null,  // Opcional si se envía IdentificacionTitular o NombreTitular. Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss. Filtra por FECHA_SINIESTRO
    string? FechaDesde = null,  // Opcional - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss. Si no se envía o es null, no se aplica filtro de fecha desde. Filtra por FECHA_SINIESTRO
    List<string>? Sponsors = null,       // Filtro opcional: lista de IDs de sponsors (filtra por ID_SPONSOR)
    List<string>? GruposProducto = null, // Filtro opcional: lista de IDs de grupos de producto (filtra por ID_GRUPO_PRODUCTO)
    List<string>? Productos = null,      // Filtro opcional: lista de nombres de productos (filtra por PRODUCTO)
    List<string>? Planes = null,         // Filtro opcional: lista de nombres de planes (filtra por PLAN)
    string? IdentificacionTitular = null, // Filtro opcional: identificación del titular (numérico, 10 caracteres) - búsqueda exacta
    string? NombreTitular = null,        // Filtro opcional: nombre del titular (búsqueda LIKE en NOMBRE_TITULAR)
    List<string>? EstadoSiniestro = null // Filtro opcional: estado del siniestro (filtra por ESTADO_SINIESTRO) - búsqueda directa
)
{
    /// <summary>
    /// Atrapa cualquier campo adicional enviado en el JSON del request (Filtros Dinámicos - Zonificación u otros)
    /// </summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

/// <summary>
/// Item individual de resultado de Reporte de Siniestros
/// Contiene solo los campos necesarios para el reporte en el orden especificado
/// Las fechas se devuelven formateadas como string: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
/// </summary>
public record ReporteSiniestrosItemDto(
    string? NumeroSiniestro,           // 1. NÚMERO DE SINIESTRO
    string? Sponsor,                   // 2. SPONSOR
    string? Poliza,                    // 3. PÓLIZA
    string? GrupoProducto,            // 4. GRUPO DE PRODUCTO
    string? Producto,                 // 5. PRODUCTO
    string? Plan,                      // 6. PLAN
    string? ProvinciaSiniestro,        // 7. PROVINCIA SINIESTRO
    string? CiudadSiniestro,           // 8. CIUDAD SINIESTRO
    string? NumeroCertificado,         // 9. NUM. CERTIFICADO
    string? IdentificacionTitular,     // 10. IDENTIFICACIÓN TITULAR
    string? NombreTitular,             // 11. NOMBRE TITULAR
    string? FechaNotificacionSiniestro, // 12. FECHA DE NOTIFICACIÓN SINIESTRO (Formato: dd/MM/yyyy)
    string? FechaSiniestro,           // 13. FECHA SINIESTRO (Formato: dd/MM/yyyy)
    string? TipoCobertura,            // 14. TIPO COBERTURA
    string? Cobertura,                // 15. COBERTURA
    string? Diagnostico,              // 16. DIAGNÓSTICO
    string? NumeroLiquidacion,        // 17. NUM. LIQUIDACIÓN
    string? FechaEntregaDocumentos,   // 18. FECHA ENTREGA DOCUMENTOS (Formato: dd/MM/yyyy)
    decimal? ValorSiniestro,           // 19. VALOR SINIESTRO
    decimal? ValorDeducible,           // 20. VALOR DEDUCIBLE
    decimal? ValorAPagar,              // 21. VALOR A PAGAR
    decimal? ValorPagado,              // 22. VALOR PAGADO
    decimal? ValorPendientePago,       // 23. VALOR PENDIENTE DE PAGO
    string? EstadoSiniestro,          // 24. ESTADO SINIESTRO
    string? FechaUltimoPago,          // 25. FECHA ÚLTIMO PAGO (Formato: dd/MM/yyyy)
    int? NumDiasAseguradora,          // 26. NUM. DÍAS ASEGURADORA
    string? IdentificacionContratante, // 27. IDENTIFICACIÓN CONTRATANTE
    string? NombreContratante,        // 28. NOMBRE CONTRATANTE
    string? IdEstadoSiniestro,        // 29. ID ESTADO SINIESTRO (en BD puede ser "3,2" o un solo valor)
    string? FechaIngresoReclamo       // 30. FECHA INGRESO RECLAMO (Formato: dd/MM/yyyy)
);

/// <summary>
/// Request para exportar Reporte de Siniestros
/// </summary>
public record ReporteSiniestrosExportarRequest(
    string? FechaHasta = null,  // Opcional si se envía IdentificacionTitular o NombreTitular. Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss. Filtra por FECHA_SINIESTRO
    string? FechaDesde = null,  // Opcional - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss. Si no se envía o es null, no se aplica filtro de fecha desde. Filtra por FECHA_SINIESTRO
    List<string>? Sponsors = null,       // Filtro opcional: lista de IDs de sponsors (filtra por ID_SPONSOR)
    List<string>? GruposProducto = null, // Filtro opcional: lista de IDs de grupos de producto (filtra por ID_GRUPO_PRODUCTO)
    List<string>? Productos = null,      // Filtro opcional: lista de nombres de productos (filtra por PRODUCTO)
    List<string>? Planes = null,         // Filtro opcional: lista de nombres de planes (filtra por PLAN)
    string? IdentificacionTitular = null, // Filtro opcional: identificación del titular (numérico, 10 caracteres) - búsqueda exacta
    string? NombreTitular = null,        // Filtro opcional: nombre del titular (búsqueda LIKE en NOMBRE_TITULAR)
    List<string>? EstadoSiniestro = null // Filtro opcional: estado del siniestro (filtra por ESTADO_SINIESTRO) - búsqueda directa
)
{
    /// <summary>
    /// Atrapa cualquier campo adicional enviado en el JSON del request (Filtros Dinámicos - Zonificación u otros)
    /// </summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

#endregion

#region Reporte de Digitalización - DTOs

/// <summary>
/// Filtros comunes para consulta y exportación del Reporte de Digitalización.
/// </summary>
/// <param name="FechaHasta">Obligatorio. Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss. Filtra por FECHA_DIGITALIZACION.</param>
/// <param name="FechaDesde">Opcional. Si no se envía o es null, no se aplica filtro de fecha desde.</param>
/// <param name="Productos">Filtro opcional: lista de IDs de productos (filtra por ID_PRODUCTO).</param>
/// <param name="Planes">Filtro opcional: lista de IDs de planes (filtra por ID_PLAN).</param>
/// <param name="Sponsors">Filtro opcional: lista de IDs de sponsors (filtra por ID_SPONSOR).</param>
/// <param name="Estado">Filtro opcional: estado de digitalización (filtra por ESTADO).</param>
/// <param name="IdentificacionTitular">Filtro opcional: identificación del titular (búsqueda exacta en IDENTIFICACION_TITULAR).</param>
public record ReporteDigitalizacionFiltrosRequest(
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Sponsors = null,
    string? Estado = null,
    string? IdentificacionTitular = null
)
{
    /// <summary>Atrapa cualquier campo adicional enviado en el JSON del request (Filtros Dinámicos).</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

/// <summary>
/// Request para consultar Reporte de Digitalización (solo filtros, sin paginación).
/// La paginación se maneja mediante query parameters en la URL (?pagina=1&tamanoPagina=25)
/// </summary>
public record ReporteDigitalizacionConsultaRequest(
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Sponsors = null,
    string? Estado = null,
    string? IdentificacionTitular = null
) : ReporteDigitalizacionFiltrosRequest(FechaHasta, FechaDesde, Productos, Planes, Sponsors, Estado, IdentificacionTitular);

/// <summary>
/// Request para exportar Reporte de Digitalización.
/// </summary>
public record ReporteDigitalizacionExportarRequest(
    string FechaHasta,
    string? FechaDesde = null,
    List<string>? Productos = null,
    List<string>? Planes = null,
    List<string>? Sponsors = null,
    string? Estado = null,
    string? IdentificacionTitular = null
) : ReporteDigitalizacionFiltrosRequest(FechaHasta, FechaDesde, Productos, Planes, Sponsors, Estado, IdentificacionTitular);

/// <summary>
/// Item individual de resultado de Reporte de Digitalización
/// Contiene solo los campos necesarios para el reporte
/// Las fechas se devuelven formateadas como string: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
/// </summary>
public record ReporteDigitalizacionItemDto(
    string? NumeroCertificado,           // 1. NUM. CERTIFICADO
    string? IdentificacionTitular,       // 2. IDENTIFICACIÓN TITULAR
    string? NombreTitular,               // 3. NOMBRE TITULAR
    string? FechaDigitalizacion,         // 4. FECHA DIGITALIZACIÓN (Formato: dd/MM/yyyy HH:mm:ss)
    string? FechaVenta,                  // 5. FECHA VENTA (Formato: dd/MM/yyyy HH:mm:ss)
    string? Estado,                      // 6. ESTADO
    string? Sponsor,                     // 7. SPONSOR
    string? Sucursal,                    // 8. SUCURSAL
    string? Producto,                    // 9. PRODUCTO
    string? Plan                         // 10. PLAN
);

/// <summary>
/// Contrato común para requests de digitalización en formato nuevo (consulta y exportar).
/// Permite reutilizar la lógica de extracción de datos en ReporteDigitalizacionMapeoHelper.
/// </summary>
public interface IRequestDigitalizacionNuevo
{
    /// <summary>Sección de búsqueda (formato estructurado).</summary>
    BusquedaDigitalizacionDto? Busqueda { get; }

    /// <summary>Sección de filtros (formato estructurado).</summary>
    FiltroDigitalizacionDto? Filtro { get; }

    /// <summary>Fecha desde (formato plano).</summary>
    string? FechaDesde { get; }

    /// <summary>Fecha hasta (formato plano).</summary>
    string? FechaHasta { get; }

    /// <summary>Sponsors (formato plano).</summary>
    List<string>? Sponsors { get; }

    /// <summary>Perfiles (formato plano).</summary>
    List<string>? Perfiles { get; }

    /// <summary>Nombre de usuario (formato plano).</summary>
    List<string>? NombreUsuario { get; }

    /// <summary>Seleccionado todos (formato plano).</summary>
    List<string>? SeleccionadoTodos { get; }

    /// <summary>Zona (formato plano).</summary>
    List<string>? Zona { get; }

    /// <summary>Sucursal (formato plano).</summary>
    List<string>? Sucursal { get; }

    /// <summary>Agencia (formato plano).</summary>
    List<string>? Agencia { get; }

    /// <summary>Tipo de reporte (formato plano).</summary>
    string? TipoReporte { get; }
}

/// <summary>
/// Request para exportar Reporte de Digitalización.
/// Admite formato con Busqueda/Filtro o formato plano (mismos parámetros que consultar) más TipoReporte.
/// </summary>
public record ReporteDigitalizacionExportarNuevoRequest : IRequestDigitalizacionNuevo
{
    /// <summary>
    /// Sección de búsqueda con filtros específicos (formato estructurado).
    /// </summary>
    public BusquedaDigitalizacionDto? Busqueda { get; init; }

    /// <summary>
    /// Sección de filtros generales (formato estructurado).
    /// </summary>
    public FiltroDigitalizacionDto? Filtro { get; init; }

    /// <summary>
    /// Fecha desde (formato plano). Mismo parámetro que consultar.
    /// </summary>
    public string? FechaDesde { get; init; }

    /// <summary>
    /// Fecha hasta (formato plano). Mismo parámetro que consultar.
    /// </summary>
    public string? FechaHasta { get; init; }

    /// <summary>
    /// Lista de IDs de sponsor (formato plano).
    /// </summary>
    public List<string>? Sponsors { get; init; }

    /// <summary>
    /// Lista de IDs de perfil (formato plano).
    /// </summary>
    public List<string>? Perfiles { get; init; }

    /// <summary>
    /// Lista de nombres/IDs de usuario (formato plano).
    /// </summary>
    public List<string>? NombreUsuario { get; init; }

    /// <summary>
    /// Indicadores de "seleccionar todos" (formato plano).
    /// </summary>
    public List<string>? SeleccionadoTodos { get; init; }

    /// <summary>
    /// Lista de IDs de zona (formato plano).
    /// </summary>
    public List<string>? Zona { get; init; }

    /// <summary>
    /// Lista de IDs de sucursal (formato plano).
    /// </summary>
    public List<string>? Sucursal { get; init; }

    /// <summary>
    /// Lista de IDs de agencia (formato plano).
    /// </summary>
    public List<string>? Agencia { get; init; }

    /// <summary>
    /// Código del tipo de reporte del catálogo: DETALLE_PAGOS_GRUPALES o DETALLE_PAGO_POR_PRODUCTO.
    /// </summary>
    public string? TipoReporte { get; init; }
}

/// <summary>
/// Request para consultar Reporte de Digitalización.
/// Admite formato con Busqueda/Filtro o formato plano (mismos parámetros que Detalle de Pagos)
/// más el tipo de reporte del catálogo (DETALLE_PAGOS_GRUPALES o DETALLE_PAGO_POR_PRODUCTO).
/// </summary>
public record ReporteDigitalizacionConsultaNuevoRequest : IRequestDigitalizacionNuevo
{
    /// <summary>
    /// Sección de búsqueda con filtros específicos (formato estructurado).
    /// </summary>
    public BusquedaDigitalizacionDto? Busqueda { get; init; }

    /// <summary>
    /// Sección de filtros generales (formato estructurado).
    /// </summary>
    public FiltroDigitalizacionDto? Filtro { get; init; }

    /// <summary>
    /// Fecha desde (formato plano, ej: dd/MM/yyyy). Mismo parámetro que Detalle de Pagos.
    /// </summary>
    public string? FechaDesde { get; init; }

    /// <summary>
    /// Fecha hasta (formato plano, ej: dd/MM/yyyy). Mismo parámetro que Detalle de Pagos.
    /// </summary>
    public string? FechaHasta { get; init; }

    /// <summary>
    /// Lista de IDs de sponsor (formato plano). Mismo parámetro que Detalle de Pagos.
    /// </summary>
    public List<string>? Sponsors { get; init; }

    /// <summary>
    /// Lista de IDs de perfil (formato plano). Mismo parámetro que Detalle de Pagos.
    /// </summary>
    public List<string>? Perfiles { get; init; }

    /// <summary>
    /// Lista de nombres/IDs de usuario (formato plano). Mismo parámetro que Detalle de Pagos.
    /// </summary>
    public List<string>? NombreUsuario { get; init; }

    /// <summary>
    /// Indicadores de "seleccionar todos" (formato plano). Mismo parámetro que Detalle de Pagos.
    /// </summary>
    public List<string>? SeleccionadoTodos { get; init; }

    /// <summary>
    /// Lista de IDs de zona para zonificación (formato plano). Mismo parámetro que Detalle de Pagos.
    /// </summary>
    public List<string>? Zona { get; init; }

    /// <summary>
    /// Lista de IDs de sucursal para zonificación (formato plano). Mismo parámetro que Detalle de Pagos.
    /// </summary>
    public List<string>? Sucursal { get; init; }

    /// <summary>
    /// Lista de IDs de agencia para zonificación (formato plano). Mismo parámetro que Detalle de Pagos.
    /// </summary>
    public List<string>? Agencia { get; init; }

    /// <summary>
    /// Código del tipo de reporte del catálogo: DETALLE_PAGOS_GRUPALES o DETALLE_PAGO_POR_PRODUCTO.
    /// </summary>
    public string? TipoReporte { get; init; }
}

/// <summary>
/// DTO para la sección de búsqueda del reporte de digitalización
/// </summary>
public record BusquedaDigitalizacionDto
{
    /// <summary>
    /// ID del estado de digitalización (GUID)
    /// </summary>
    public string? Estado { get; init; }

    /// <summary>
    /// ID del documento (GUID)
    /// </summary>
    public string? Documentos { get; init; }

    /// <summary>
    /// ID del sponsor/compañía (GUID)
    /// </summary>
    public string? Sponsor { get; init; }

    /// <summary>
    /// Identificación del titular (búsqueda por identificación)
    /// </summary>
    public string? IdentificacionTitular { get; init; }
}

/// <summary>
/// DTO para la sección de filtros del reporte de digitalización
/// </summary>
public record FiltroDigitalizacionDto
{
    /// <summary>
    /// Grupo de producto (ej: PLAN_VIDA)
    /// </summary>
    public string? GProducto { get; init; }

    /// <summary>
    /// Producto (ej: PLAN_BASICO)
    /// </summary>
    public string? Productos { get; init; }

    /// <summary>
    /// Plan (ej: PLATA)
    /// </summary>
    public string? Plan { get; init; }

    /// <summary>
    /// Región (ej: ORIENTE)
    /// </summary>
    public string? Region { get; init; }

    /// <summary>
    /// Zona (ej: CENTRO)
    /// </summary>
    public string? Zona { get; init; }

    /// <summary>
    /// Agencia (ej: MATRIZ)
    /// </summary>
    public string? Agencia { get; init; }

    /// <summary>
    /// Asesor (ej: CARLOS_SANCHEZ)
    /// </summary>
    public string? Asesor { get; init; }

    /// <summary>
    /// Fecha desde (formato ISO 8601: yyyy-MM-ddTHH:mm:ss.fffZ)
    /// </summary>
    public DateTime? FechaDesde { get; init; }

    /// <summary>
    /// Fecha hasta (formato ISO 8601: yyyy-MM-ddTHH:mm:ss.fffZ)
    /// </summary>
    public DateTime? FechaHasta { get; init; }
}

#endregion

#region Reporte de Requerimientos - DTOs

/// <summary>
/// Request para consultar Reporte de Requerimientos (solo filtros, sin paginación)
/// La paginación se maneja mediante query parameters en la URL (?pagina=1&tamanoPagina=25)
/// </summary>
public record ReporteRequerimientosConsultaRequest(
    string FechaHasta,  // Obligatorio - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss. Filtra por FECHA_NOTIFICACION_REQUERIMIENTO
    string? FechaDesde = null,  // Opcional - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss. Si no se envía o es null, no se aplica filtro de fecha desde
    List<string>? Estados = null,      // Filtro opcional: lista de IDs de estados (filtra por ID_ESTADO)
    List<string>? TiposSolicitud = null,         // Filtro opcional: lista de IDs de tipos de solicitud (filtra por ID_TIPO_EVENTO)
    List<string>? Sponsors = null       // Filtro opcional: lista de IDs de sponsors (filtra por ID_SPONSOR)
)
{
    /// <summary>
    /// Atrapa cualquier campo adicional enviado en el JSON del request (Filtros Dinámicos)
    /// </summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

/// <summary>
/// Item individual de resultado de Reporte de Requerimientos
/// Contiene solo los campos necesarios para el reporte
/// Las fechas se devuelven formateadas como string: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss
/// </summary>
public record ReporteRequerimientosItemDto(
    [property: ExcelColumn(Name = "Solicitud", Order = 1)]
    string? Solicitud,                           // 1. SOLICITUD

    [property: ExcelColumn(Name = "Tipo Solicitud", Order = 2)]
    string? TipoSolicitud,                      // 2. TIPO_SOLICITUD

    [property: ExcelColumn(Name = "Estado", Order = 3)]
    string? Estado,                             // 3. ESTADO

    [property: ExcelColumn(Name = "ID Estado", Order = 4)]
    string? IdEstado,                           // 4. ID_ESTADO

    [property: ExcelColumn(Name = "ID Tipo Evento", Order = 5)]
    string? IdTipoEvento,                      // 5. ID_TIPO_EVENTO

    [property: ExcelColumn(Name = "ID Solicitante", Order = 6)]
    string? IdSolicitante,                      // 6. ID_SOLICITANTE

    [property: ExcelColumn(Name = "Identificación Solicitante", Order = 7)]
    string? IdentificacionSolicitante,         // 7. IDENTIFICACION_SOLICITANTE

    [property: ExcelColumn(Name = "Nombre Solicitante", Order = 8)]
    string? NombreSolicitante,                  // 8. NOMBRE_SOLICITANTE

    [property: ExcelColumn(Name = "Teléfono Solicitante", Order = 9)]
    string? TelefonoSolicitante,               // 9. TELEFONO_SOLICITANTE

    [property: ExcelColumn(Name = "Relación Titular", Order = 10)]
    string? RelacionTitular,                    // 10. RELACION_TITULAR

    [property: ExcelColumn(Name = "ID Sponsor", Order = 11)]
    string? IdSponsor,                         // 11. ID_SPONSOR

    [property: ExcelColumn(Name = "Sponsor", Order = 12)]
    string? Sponsor,                            // 12. SPONSOR

    [property: ExcelColumn(Name = "Fecha Notificación Requerimiento", Order = 13)]
    string? FechaNotificacionRequerimiento,     // 13. FECHA_NOTIFICACION_REQUERIMIENTO (Formato: dd/MM/yyyy HH:mm:ss)

    [property: ExcelColumn(Name = "ID Gestor Solicitud", Order = 14)]
    string? IdGestorSolicitud,                  // 14. ID_GESTOR_SOLICITUD

    [property: ExcelColumn(Name = "Gestor Solicitud", Order = 15)]
    string? GestorSolicitud,                    // 15. GESTOR_SOLICITUD

    [property: ExcelColumn(Name = "Observación", Order = 16)]
    string? Observacion,                        // 16. OBSERVACION

    [property: ExcelColumn(Name = "Observación Fecha Usuario", Order = 17)]
    string? ObservacionFechaUsuario             // 17. OBSERVACION_FECHA_USUARIO
);

/// <summary>
/// Request para exportar Reporte de Requerimientos
/// </summary>
public record ReporteRequerimientosExportarRequest(
    string FechaHasta,  // Obligatorio - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss. Filtra por FECHA_NOTIFICACION_REQUERIMIENTO
    string? FechaDesde = null,  // Opcional - Formato: dd/MM/yyyy o dd/MM/yyyy HH:mm:ss. Si no se envía o es null, no se aplica filtro de fecha desde
    List<string>? Estados = null,      // Filtro opcional: lista de IDs de estados (filtra por ID_ESTADO)
    List<string>? TiposSolicitud = null,         // Filtro opcional: lista de IDs de tipos de solicitud (filtra por ID_TIPO_EVENTO)
    List<string>? Sponsors = null       // Filtro opcional: lista de IDs de sponsors (filtra por ID_SPONSOR)
)
{
    /// <summary>
    /// Atrapa cualquier campo adicional enviado en el JSON del request (Filtros Dinámicos)
    /// </summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}

#endregion

#region Reporte Liquidación Resumen

/// <summary>
/// Request para consultar el Reporte de Liquidación Resumen.
/// Filtro por período año-mes (formato: yyyy-MM, ej. 2025-10).
/// </summary>
/// <param name="FechaAnioMes">Período obligatorio en formato año-mes (yyyy-MM).</param>
public record ReporteLiquidacionResumenConsultaRequest(string FechaAnioMes);

/// <summary>
/// Request para exportar el Reporte de Liquidación Resumen.
/// </summary>
public record ReporteLiquidacionResumenExportarRequest(string FechaAnioMes);

/// <summary>
/// Item del Reporte de Liquidación Resumen (resultado del query sobre sl_rp_liquidacion_cabecera_resumen y tablas relacionadas).
/// </summary>
public class ReporteLiquidacionResumenItemDto
{
    [property: ExcelColumn(Name = "FECHA_ANIO_MES", Order = 1)]
    public string? FechaAnioMes { get; set; }

    [property: ExcelColumn(Name = "SPONSOR", Order = 2)]
    public string? Sponsor { get; set; }

    [property: ExcelColumn(Name = "PRODUCTO", Order = 3)]
    public string? Producto { get; set; }

    [property: ExcelColumn(Name = "PLANES_VENDIDO", Order = 4)]
    public decimal? PlanesVendido { get; set; }

    [property: ExcelColumn(Name = "COBROS_REALIZADOS", Order = 5)]
    public decimal? CobrosRealizados { get; set; }

    [property: ExcelColumn(Name = "PRIMEROS_PAGOS", Order = 6)]
    public decimal? PrimerosPagos { get; set; }

    [property: ExcelColumn(Name = "PAGOS_RECURRENTES", Order = 7)]
    public decimal? PagosRecurrentes { get; set; }

    [property: ExcelColumn(Name = "NO_COBRADOS", Order = 8)]
    public decimal? NoCobrados { get; set; }

    [property: ExcelColumn(Name = "TOTAL_SD", Order = 9)]
    public decimal? TotalSd { get; set; }

    [property: ExcelColumn(Name = "DEVOLUCIONES", Order = 10)]
    public decimal? Devoluciones { get; set; }

    [property: ExcelColumn(Name = "TOTAL_VENTAS", Order = 11)]
    public decimal? TotalVentas { get; set; }

    [property: ExcelColumn(Name = "CMP_VALOR_NOTAS", Order = 12)]
    public decimal? CmpValorNotas { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? IdJson { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? DescripcionJson { get; set; }
}

/// <summary>
/// Request para consultar el Reporte de Liquidación Mensual por Producto.
/// Filtro por período año-mes (formato: yyyy-MM).
/// </summary>
/// <param name="FechaAnioMes">Período obligatorio en formato año-mes (yyyy-MM).</param>
public record ReporteLiquidacionMensualProductoConsultaRequest(string FechaAnioMes);

/// <summary>
/// Request para exportar el Reporte de Liquidación Mensual por Producto.
/// </summary>
public record ReporteLiquidacionMensualProductoExportarRequest(string FechaAnioMes);

/// <summary>
/// Item del Reporte de Liquidación Mensual por Producto (sl_rp_liquidacion_mensual_producto).
/// </summary>
public class ReporteLiquidacionMensualProductoItemDto
{
    [property: ExcelColumn(Name = "FECHA_ANIO_MES", Order = 1)]
    public string? FechaAnioMes { get; set; }

    [property: ExcelColumn(Name = "SPONSOR", Order = 2)]
    public string? Sponsor { get; set; }

    [property: ExcelColumn(Name = "PRODUCTO", Order = 3)]
    public string? Producto { get; set; }

    [property: ExcelColumn(Name = "MONTO_TOTAL", Order = 4)]
    public decimal? MontoTotal { get; set; }

    [property: ExcelColumn(Name = "NUMERO_PAGOS", Order = 5)]
    public decimal? NumeroPagos { get; set; }

    [property: ExcelColumn(Name = "TARIFA_VIGENTE", Order = 6)]
    public string? TarifaVigente { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? IdJson { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? DescripcionJson { get; set; }
}

/// <summary>
/// Request para consultar el Reporte de Liquidación Distribución de Primas.
/// Filtro por período año-mes (formato: yyyy-MM).
/// </summary>
/// <param name="FechaAnioMes">Período obligatorio en formato año-mes (yyyy-MM).</param>
public record ReporteLiquidacionDistribucionPrimasConsultaRequest(string FechaAnioMes);

/// <summary>
/// Request para exportar el Reporte de Liquidación Distribución de Primas.
/// </summary>
public record ReporteLiquidacionDistribucionPrimasExportarRequest(string FechaAnioMes);

/// <summary>
/// Item del Reporte de Liquidación Distribución de Primas (sl_rp_liquidacion_distribucion_primas, agrupado por FECHA_ANIO_MES, ID_PLAN_PRODUCTO, SPONSOR, ID_JSON, DESCRIPCION_JSON).
/// </summary>
public class ReporteLiquidacionDistribucionPrimasItemDto
{
    [property: ExcelColumn(Name = "FECHA_ANIO_MES", Order = 1)]
    public string? FechaAnioMes { get; set; }

    [property: ExcelColumn(Name = "ID_PLAN_PRODUCTO", Order = 2)]
    public int? IdPlanProducto { get; set; }

    [property: ExcelColumn(Name = "SPONSOR", Order = 3)]
    public string? Sponsor { get; set; }

    [property: ExcelColumn(Name = "MONTO_TOTAL", Order = 4)]
    public decimal? MontoTotal { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? IdJson { get; set; }

    [property: ExcelColumn(Hidden = true)]
    public string? DescripcionJson { get; set; }
}

#endregion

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
