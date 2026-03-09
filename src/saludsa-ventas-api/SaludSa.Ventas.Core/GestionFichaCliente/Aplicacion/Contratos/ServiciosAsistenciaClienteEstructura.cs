using System.Text.Json;
using System.Text.Json.Serialization;
using static SaludSa.Ventas.Core.Proveedores.Domain.Enum;

namespace SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

/// <summary>
/// Convierte valores JSON numéricos (int, long o double) a int para compatibilidad con APIs que devuelven contract_id como decimal.
/// </summary>
internal sealed class IntDesdeNumeroJsonConverter : JsonConverter<int>
{
    /// <inheritdoc />
    public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
        {
            if (reader.TryGetInt32(out var i))
                return i;
            if (reader.TryGetInt64(out var l))
                return (int)l;
            if (reader.TryGetDouble(out var d))
                return (int)d;
        }

        throw new JsonException($"Se esperaba un número para contract_id, se obtuvo {reader.TokenType}.");
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options) =>
        writer.WriteNumberValue(value);
}

/// <summary>
/// Estructura de respuesta de CustomerSupport getAssistanceServicesByClientCompany.
/// Coincide con el JSON: status, data (spouse, assistances_list), error, message.
/// </summary>
public record ServiciosAsistenciaClienteResponse
{
    /// <summary>Indica si la operación fue exitosa</summary>
    [JsonPropertyName("status")]
    public bool Status { get; init; }

    /// <summary>Datos de la respuesta (spouse, assistances_list)</summary>
    [JsonPropertyName("data")]
    public ServiciosAsistenciaData? Data { get; init; }

    /// <summary>Información de error si status es false</summary>
    [JsonPropertyName("error")]
    public ServiciosAsistenciaError? Error { get; init; }

    /// <summary>Mensaje general</summary>
    [JsonPropertyName("message")]
    public string? Message { get; init; }
}

/// <summary>
/// Bloque data de la respuesta (spouse, assistances_list)
/// </summary>
public record ServiciosAsistenciaData
{
    /// <summary>Cónyuge</summary>
    [JsonPropertyName("spouse")]
    public string? Spouse { get; init; }

    /// <summary>Lista de asistencias del cliente</summary>
    [JsonPropertyName("assistances_list")]
    public List<AssistancesListItem>? AssistancesList { get; init; }
}

/// <summary>
/// Elemento de la lista de asistencias
/// </summary>
public record AssistancesListItem
{
    /// <summary>ID del contrato (la API externa puede devolverlo como número decimal, ej. 877595.0)</summary>
    [JsonPropertyName("contract_id")]
    [JsonConverter(typeof(IntDesdeNumeroJsonConverter))]
    public int ContractId { get; init; }

    /// <summary>Nombre del sponsor</summary>
    [JsonPropertyName("sponsor_name")]
    public string? SponsorName { get; init; }

    /// <summary>Nombre del producto</summary>
    [JsonPropertyName("product_name")]
    public string? ProductName { get; init; }

    /// <summary>Nombre del servicio</summary>
    [JsonPropertyName("service_name")]
    public string? ServiceName { get; init; }

    /// <summary>Estado</summary>
    [JsonPropertyName("status")]
    public string? Status { get; init; }

    /// <summary>Fecha límite del servicio</summary>
    [JsonPropertyName("service_deadline")]
    public DateTime? ServiceDeadline { get; init; }

    /// <summary>Fecha del último pago</summary>
    [JsonPropertyName("last_payment_date")]
    public DateTime? LastPaymentDate { get; init; }
}

/// <summary>
/// Bloque error de la respuesta
/// </summary>
public record ServiciosAsistenciaError
{
    /// <summary>Código de error</summary>
    [JsonPropertyName("code")]
    public int Code { get; init; }

    /// <summary>Título del error</summary>
    [JsonPropertyName("title")]
    public string? Title { get; init; }

    /// <summary>Mensaje del error</summary>
    [JsonPropertyName("message")]
    public string? Message { get; init; }

    /// <summary>Mensaje de depuración</summary>
    [JsonPropertyName("debugMessage")]
    public string? DebugMessage { get; init; }
}

/// <summary>
/// Estructura de respuesta de CustomerSupport POST assistanceRequest.
/// Coincide con el JSON: status, data (customer_service_id), error, message.
/// </summary>
public record CrearSolicitudAsistenciaResponse
{
    /// <summary>Indica si la operación fue exitosa</summary>
    [JsonPropertyName("status")]
    public bool Status { get; init; }

    /// <summary>Datos de la respuesta (customer_service_id)</summary>
    [JsonPropertyName("data")]
    public CrearSolicitudAsistenciaData? Data { get; init; }

    /// <summary>Información de error si status es false</summary>
    [JsonPropertyName("error")]
    public ServiciosAsistenciaError? Error { get; init; }

    /// <summary>Mensaje general</summary>
    [JsonPropertyName("message")]
    public string? Message { get; init; }
}

/// <summary>
/// Bloque data de la respuesta de assistanceRequest (customer_service_id)
/// </summary>
public record CrearSolicitudAsistenciaData
{
    /// <summary>ID del servicio al cliente creado</summary>
    [JsonPropertyName("customer_service_id")]
    public int CustomerServiceId { get; init; }
}

/// <summary>
/// Cuerpo de la solicitud para crear solicitud de asistencia (POST api/CustomerSupport/assistanceRequest)
/// </summary>
public record CrearSolicitudAsistenciaRequest
{
    /// <summary>ID del contrato</summary>
    [JsonPropertyName("contract_id")]
    public int ContractId { get; init; }

    /// <summary>ID del tipo de solicitud</summary>
    [JsonPropertyName("request_type_id")]
    public TipoAsistencia RequestTypeId { get; init; }

    /// <summary>ID del usuario</summary>
    [JsonPropertyName("user_id")]
    public int UserId { get; init; }
}
