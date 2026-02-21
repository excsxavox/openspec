using System.Text.Json.Serialization;

namespace SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

/// <summary>
/// DTO que representa un dependiente obtenido de Affinity API
/// </summary>
public record DependienteAffinityDto
{
    /// <summary>
    /// ID del dependiente
    /// </summary>
    public int Dependent_id { get; init; }

    /// <summary>
    /// Número de identificación
    /// </summary>
    public string Identification { get; init; } = string.Empty;

    /// <summary>
    /// Tipo de documento de identificación
    /// </summary>
    public string Identification_type { get; init; } = string.Empty;

    /// <summary>
    /// Nombres del dependiente
    /// </summary>
    public string Names { get; init; } = string.Empty;

    /// <summary>
    /// Apellidos del dependiente
    /// </summary>
    public string Surnames { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de nacimiento (formato ISO 8601 o "dd-MM-yyyy")
    /// </summary>
    public string? Birthdate { get; init; }

    /// <summary>
    /// Parentesco con el titular (Hijo/a, Cónyuge, etc.)
    /// </summary>
    public string Relationship { get; init; } = string.Empty;

    /// <summary>
    /// Género del dependiente
    /// </summary>
    public string Gender { get; init; } = string.Empty;

    /// <summary>
    /// Edad del dependiente
    /// </summary>
    public int Age { get; init; }
}

/// <summary>
/// DTO que representa la respuesta completa de la API de dependientes de Affinity
/// </summary>
public record DependientesAffinityRespuesta
{
    /// <summary>
    /// Indica si la operación fue exitosa
    /// </summary>
    public bool Status { get; init; }

    /// <summary>
    /// Lista de dependientes
    /// </summary>
    public List<DependienteAffinityDto>? Data { get; init; }

    /// <summary>
    /// Información de error si existe
    /// </summary>
    public ErrorInfoDto? Error { get; init; }

    /// <summary>
    /// Mensaje de la respuesta
    /// </summary>
    public string? Message { get; init; }
}

/// <summary>
/// DTO que representa un instalmento (cuota de pago) obtenido de Affinity API
/// </summary>
public record InstalmentoAffinityDto
{
    /// <summary>
    /// ID del instalmento de pago
    /// </summary>
    public int PaymentInstallmentId { get; init; }

    /// <summary>
    /// ID del contrato
    /// </summary>
    public int ContractId { get; init; }

    /// <summary>
    /// Número de la cuota de pago
    /// </summary>
    public int PaymentInstallmentNumber { get; init; }

    /// <summary>
    /// Fecha de vencimiento del pago (formato ISO 8601)
    /// </summary>
    public string? DateToPay { get; init; }

    /// <summary>
    /// Fecha de creación (formato ISO 8601)
    /// </summary>
    public string? CreatedDate { get; init; }

    /// <summary>
    /// Fecha de pago (formato ISO 8601, puede ser null si no está pagado)
    /// </summary>
    public string? DatePaid { get; init; }

    /// <summary>
    /// Monto de la cuota
    /// </summary>
    public decimal InstallmentAmount { get; init; }

    /// <summary>
    /// Nombre del estado del instalmento
    /// </summary>
    public string InstallmentStatusName { get; init; } = string.Empty;
}

/// <summary>
/// DTO que representa los datos de pagos e instalmentos obtenidos de Affinity API
/// </summary>
public record PagosInstalmentosAffinityDto
{
    /// <summary>
    /// Total de pagos
    /// </summary>
    public decimal Total { get; init; }

    /// <summary>
    /// Total pagado
    /// </summary>
    public decimal TotalPaid { get; init; }

    /// <summary>
    /// Total de notas de crédito
    /// </summary>
    public decimal TotalCreditNote { get; init; }

    /// <summary>
    /// Lista de instalmentos (cuotas de pago)
    /// </summary>
    public List<InstalmentoAffinityDto> Installments { get; init; } = new();
}

/// <summary>
/// DTO que representa la respuesta completa de la API de pagos e instalmentos de Affinity
/// </summary>
public record PagosInstalmentosAffinityRespuesta
{
    /// <summary>
    /// Indica si la operación fue exitosa
    /// </summary>
    public bool Status { get; init; }

    /// <summary>
    /// Datos de pagos e instalmentos
    /// </summary>
    public PagosInstalmentosAffinityDto? Data { get; init; }

    /// <summary>
    /// Información de error si existe
    /// </summary>
    public ErrorInfoDto? Error { get; init; }

    /// <summary>
    /// Mensaje de la respuesta
    /// </summary>
    public string? Message { get; init; }
}

/// <summary>
/// DTO para información de error de Affinity
/// </summary>
public record ErrorInfoDto
{
    /// <summary>
    /// Mensaje de error
    /// </summary>
    public string? Message { get; init; }
}

#region CustomerSupport - Cancelaciones

/// <summary>
/// DTO que representa una cancelación obtenida de CustomerSupport API
/// </summary>
public record CancelacionCustomerSupportDto
{
    /// <summary>
    /// Título de la cancelación
    /// </summary>
    [JsonPropertyName("title")]
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// ID de la compañía (mapeado desde company_id)
    /// </summary>
    [JsonPropertyName("company_id")]
    public int CompanyId { get; init; }

    /// <summary>
    /// ID del plan (mapeado desde plan_id)
    /// </summary>
    [JsonPropertyName("plan_id")]
    public int PlanId { get; init; }

    /// <summary>
    /// Nombre de la compañía (mapeado desde company_name)
    /// </summary>
    [JsonPropertyName("company_name")]
    public string CompanyName { get; init; } = string.Empty;

    /// <summary>
    /// Nombre del plan (mapeado desde plan_name)
    /// </summary>
    [JsonPropertyName("plan_name")]
    public string PlanName { get; init; } = string.Empty;

    /// <summary>
    /// Fecha del evento (formato ISO 8601, mapeado desde event_date)
    /// </summary>
    [JsonPropertyName("event_date")]
    public string EventDate { get; init; } = string.Empty;

    /// <summary>
    /// Razón de la cancelación
    /// </summary>
    [JsonPropertyName("reason")]
    public string Reason { get; init; } = string.Empty;

    /// <summary>
    /// Usuario que realizó la cancelación
    /// </summary>
    [JsonPropertyName("user")]
    public string User { get; init; } = string.Empty;
}

/// <summary>
/// DTO que representa la respuesta completa de la API de cancelaciones de CustomerSupport
/// </summary>
public record CancelacionesCustomerSupportRespuesta
{
    /// <summary>
    /// Indica si la operación fue exitosa
    /// </summary>
    public bool Status { get; init; }

    /// <summary>
    /// Lista de cancelaciones
    /// </summary>
    public List<CancelacionCustomerSupportDto>? Data { get; init; }

    /// <summary>
    /// Información de error si existe
    /// </summary>
    public ErrorCustomerSupportDto? Error { get; init; }

    /// <summary>
    /// Mensaje de la respuesta
    /// </summary>
    public string? Message { get; init; }
}

/// <summary>
/// DTO para información de error de CustomerSupport
/// </summary>
public record ErrorCustomerSupportDto
{
    /// <summary>
    /// Código de error
    /// </summary>
    public int Code { get; init; }

    /// <summary>
    /// Título del error
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// Mensaje de error
    /// </summary>
    public string? Message { get; init; }

    /// <summary>
    /// Mensaje de debug
    /// </summary>
    public string? DebugMessage { get; init; }
}

#endregion
