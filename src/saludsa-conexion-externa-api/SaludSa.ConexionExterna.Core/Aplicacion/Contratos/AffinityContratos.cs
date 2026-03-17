using System.Text.Json.Serialization;

namespace SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

/// <summary>
/// DTO que representa un dependiente obtenido de Affinity API.
/// Nombres de propiedad con JsonPropertyName para aceptar snake_case de la API ({ "dependent_id", "identification_type", ... }).
/// </summary>
public record DependienteAffinityDto
{
    /// <summary>
    /// ID del dependiente
    /// </summary>
    [JsonPropertyName("dependent_id")]
    public int Dependent_id { get; init; }

    /// <summary>
    /// Número de identificación
    /// </summary>
    [JsonPropertyName("identification")]
    public string Identification { get; init; } = string.Empty;

    /// <summary>
    /// Tipo de documento de identificación
    /// </summary>
    [JsonPropertyName("identification_type")]
    public string Identification_type { get; init; } = string.Empty;

    /// <summary>
    /// Nombres del dependiente
    /// </summary>
    [JsonPropertyName("names")]
    public string Names { get; init; } = string.Empty;

    /// <summary>
    /// Apellidos del dependiente
    /// </summary>
    [JsonPropertyName("surnames")]
    public string Surnames { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de nacimiento (formato ISO 8601 o "dd-MM-yyyy")
    /// </summary>
    [JsonPropertyName("birthdate")]
    public string? Birthdate { get; init; }

    /// <summary>
    /// Parentesco con el titular (Hijo/a, Cónyuge, etc.)
    /// </summary>
    [JsonPropertyName("relationship")]
    public string Relationship { get; init; } = string.Empty;

    /// <summary>
    /// Género del dependiente
    /// </summary>
    [JsonPropertyName("gender")]
    public string Gender { get; init; } = string.Empty;

    /// <summary>
    /// Edad del dependiente
    /// </summary>
    [JsonPropertyName("age")]
    public int Age { get; init; }
}

/// <summary>
/// DTO que representa la respuesta completa de la API de dependientes de Affinity ({ "status", "data", "error", "message" }).
/// </summary>
public record DependientesAffinityRespuesta
{
    /// <summary>
    /// Indica si la operación fue exitosa
    /// </summary>
    [JsonPropertyName("status")]
    public bool Status { get; init; }

    /// <summary>
    /// Lista de dependientes
    /// </summary>
    [JsonPropertyName("data")]
    public List<DependienteAffinityDto>? Data { get; init; }

    /// <summary>
    /// Información de error si existe
    /// </summary>
    [JsonPropertyName("error")]
    public ErrorInfoDto? Error { get; init; }

    /// <summary>
    /// Mensaje de la respuesta
    /// </summary>
    [JsonPropertyName("message")]
    public string? Message { get; init; }
}

/// <summary>
/// DTO que representa un instalmento (cuota de pago) obtenido de Affinity API.
/// La API devuelve snake_case (payment_installment_id, date_to_pay, etc.).
/// </summary>
public record InstalmentoAffinityDto
{
    /// <summary>
    /// ID del instalmento de pago
    /// </summary>
    [JsonPropertyName("payment_installment_id")]
    public int PaymentInstallmentId { get; init; }

    /// <summary>
    /// ID del contrato
    /// </summary>
    [JsonPropertyName("contract_id")]
    public int ContractId { get; init; }

    /// <summary>
    /// Número de la cuota de pago
    /// </summary>
    [JsonPropertyName("payment_installment_number")]
    public int PaymentInstallmentNumber { get; init; }

    /// <summary>
    /// Fecha de vencimiento del pago (formato ISO 8601)
    /// </summary>
    [JsonPropertyName("date_to_pay")]
    public string? DateToPay { get; init; }

    /// <summary>
    /// Fecha de creación (formato ISO 8601)
    /// </summary>
    [JsonPropertyName("created_date")]
    public string? CreatedDate { get; init; }

    /// <summary>
    /// Fecha de pago (formato ISO 8601, puede ser null si no está pagado)
    /// </summary>
    [JsonPropertyName("date_paid")]
    public string? DatePaid { get; init; }

    /// <summary>
    /// Monto de la cuota
    /// </summary>
    [JsonPropertyName("installment_amount")]
    public decimal InstallmentAmount { get; init; }

    /// <summary>
    /// Nombre del estado del instalmento
    /// </summary>
    [JsonPropertyName("installment_status_name")]
    public string InstallmentStatusName { get; init; } = string.Empty;
}

/// <summary>
/// DTO que representa los datos de pagos e instalmentos obtenidos de Affinity API.
/// La API devuelve "total", "Total_paid", "total_credit_note", "installments".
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
    [JsonPropertyName("Total_paid")]
    public decimal TotalPaid { get; init; }

    /// <summary>
    /// Total de notas de crédito
    /// </summary>
    [JsonPropertyName("total_credit_note")]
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
/// DTO que representa un producto de requerimiento obtenido de Affinity API.
/// La API devuelve IDs numéricos como float (ej. 3.0); se usan double para deserializar y se convierten a int al mapear.
/// </summary>
public record ProductoRequerimientoAffinityDto
{
    /// <summary>
    /// ID del producto (API puede devolver 3.0)
    /// </summary>
    [JsonPropertyName("product_id")]
    public double ProductId { get; init; }

    /// <summary>
    /// Nombre del producto
    /// </summary>
    [JsonPropertyName("product_name")]
    public string ProductName { get; init; } = string.Empty;

    /// <summary>
    /// ID del grupo de producto (API puede devolver 3.0)
    /// </summary>
    [JsonPropertyName("product_group_id")]
    public double ProductGroupId { get; init; }

    /// <summary>
    /// Nombre del grupo de producto
    /// </summary>
    [JsonPropertyName("product_group_name")]
    public string ProductGroupName { get; init; } = string.Empty;

    /// <summary>
    /// ID del plan (API puede devolver 3.0)
    /// </summary>
    [JsonPropertyName("plan_id")]
    public double PlanId { get; init; }

    /// <summary>
    /// Nombre del plan
    /// </summary>
    [JsonPropertyName("plan_name")]
    public string PlanName { get; init; } = string.Empty;

    /// <summary>
    /// ID del contrato (API puede devolver como número)
    /// </summary>
    [JsonPropertyName("contract_id")]
    public double ContractId { get; init; }

    /// <summary>
    /// ID del cliente (API puede devolver como número)
    /// </summary>
    [JsonPropertyName("client_id")]
    public double ClientId { get; init; }

    /// <summary>
    /// Número de certificado
    /// </summary>
    [JsonPropertyName("certificate_number")]
    public string CertificateNumber { get; init; } = string.Empty;

    /// <summary>
    /// Nombre del estado del contrato
    /// </summary>
    [JsonPropertyName("state_contract_name")]
    public string StateContractName { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de inicio (formato ISO 8601)
    /// </summary>
    [JsonPropertyName("start_Date")]
    public string StartDate { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de fin (formato ISO 8601)
    /// </summary>
    [JsonPropertyName("end_date")]
    public string EndDate { get; init; } = string.Empty;
}

/// <summary>
/// Resultado del caso de uso de productos de requerimiento (listo para que el adaptador lo exponga por gRPC).
/// </summary>
public record ObtenerProductosRequerimientoResultado
{
    /// <summary>
    /// Indica si la operación fue exitosa
    /// </summary>
    public bool Exito { get; init; }

    /// <summary>
    /// Mensaje descriptivo
    /// </summary>
    public string Mensaje { get; init; } = string.Empty;

    /// <summary>
    /// Lista de productos de requerimiento
    /// </summary>
    public List<ProductoRequerimientoItemDto> Productos { get; init; } = new();
}

/// <summary>
/// DTO de salida del caso de uso de productos de requerimiento (forma normalizada para la aplicación).
/// </summary>
public record ProductoRequerimientoItemDto
{
    /// <summary>
    /// Nombre del plan/producto (compatibilidad)
    /// </summary>
    public string Plan { get; init; } = string.Empty;

    /// <summary>
    /// ID del cliente
    /// </summary>
    public int ClientId { get; init; }

    /// <summary>
    /// Fecha de inicio
    /// </summary>
    public string StartDate { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de fin
    /// </summary>
    public string EndDate { get; init; } = string.Empty;

    /// <summary>
    /// ID del contrato
    /// </summary>
    public int ContractId { get; init; }

    /// <summary>
    /// Número de certificado
    /// </summary>
    public string CertificateNumber { get; init; } = string.Empty;

    /// <summary>
    /// ID del producto
    /// </summary>
    public int ProductId { get; init; }

    /// <summary>
    /// Nombre del producto
    /// </summary>
    public string ProductName { get; init; } = string.Empty;

    /// <summary>
    /// ID del grupo de producto
    /// </summary>
    public int ProductGroupId { get; init; }

    /// <summary>
    /// Nombre del grupo de producto
    /// </summary>
    public string ProductGroupName { get; init; } = string.Empty;

    /// <summary>
    /// ID del plan
    /// </summary>
    public int PlanId { get; init; }

    /// <summary>
    /// Nombre del plan
    /// </summary>
    public string PlanName { get; init; } = string.Empty;

    /// <summary>
    /// Nombre del estado del contrato
    /// </summary>
    public string StateContractName { get; init; } = string.Empty;
}

/// <summary>
/// DTO que representa la respuesta completa de la API de productos de requerimiento de Affinity
/// </summary>
public record ProductosRequerimientoAffinityRespuesta
{
    /// <summary>
    /// Indica si la operación fue exitosa
    /// </summary>
    [JsonPropertyName("status")]
    public bool Status { get; init; }

    /// <summary>
    /// Lista de productos de requerimiento
    /// </summary>
    [JsonPropertyName("data")]
    public List<ProductoRequerimientoAffinityDto>? Data { get; init; }

    /// <summary>
    /// Información de error si existe
    /// </summary>
    [JsonPropertyName("error")]
    public ErrorInfoDto? Error { get; init; }

    /// <summary>
    /// Mensaje de la respuesta
    /// </summary>
    [JsonPropertyName("message")]
    public string? Message { get; init; }
}

/// <summary>
/// DTO que representa la solicitud para generar un requerimiento en Affinity API
/// </summary>
public record GenerarRequerimientoAffinityRequest
{
    /// <summary>
    /// ID de la compañía
    /// </summary>
    [JsonPropertyName("company_id")]
    public int CompanyId { get; init; }

    /// <summary>
    /// Número de identificación
    /// </summary>
    [JsonPropertyName("identification")]
    public string Identification { get; init; } = string.Empty;

    /// <summary>
    /// ID del cliente
    /// </summary>
    [JsonPropertyName("client_id")]
    public int ClientId { get; init; }

    /// <summary>
    /// ID del tipo de requerimiento
    /// </summary>
    [JsonPropertyName("type_requirement_id")]
    public int TypeRequirementId { get; init; }

    /// <summary>
    /// ID del tipo de solicitante
    /// </summary>
    [JsonPropertyName("requester_type_id")]
    public int RequesterTypeId { get; init; }

    /// <summary>
    /// ID del contrato
    /// </summary>
    [JsonPropertyName("contract_id")]
    public int ContractId { get; init; }

    /// <summary>
    /// Relación del solicitante con el titular
    /// </summary>
    [JsonPropertyName("relationship_requester")]
    public string RelationshipRequester { get; init; } = string.Empty;

    /// <summary>
    /// Nombre del solicitante
    /// </summary>
    [JsonPropertyName("requester_name")]
    public string RequesterName { get; init; } = string.Empty;

    /// <summary>
    /// Teléfono de contacto
    /// </summary>
    [JsonPropertyName("contact_phone")]
    public string ContactPhone { get; init; } = string.Empty;

    /// <summary>
    /// Observaciones
    /// </summary>
    [JsonPropertyName("observation")]
    public string Observation { get; init; } = string.Empty;
}

/// <summary>
/// DTO que representa los datos de respuesta al generar un requerimiento en Affinity API
/// </summary>
public record GenerarRequerimientoAffinityDto
{
    /// <summary>
    /// ID del evento del flujo de requerimiento (Affinity devuelve requirement_flow_event_id)
    /// </summary>
    [JsonPropertyName("requirement_flow_event_id")]
    public int RequirementFlowEventId { get; init; }
}

/// <summary>
/// DTO que representa la respuesta completa de la API de generación de requerimiento de Affinity
/// </summary>
public record GenerarRequerimientoAffinityRespuesta
{
    /// <summary>
    /// Indica si la operación fue exitosa
    /// </summary>
    public bool Status { get; init; }

    /// <summary>
    /// Datos del requerimiento generado
    /// </summary>
    public GenerarRequerimientoAffinityDto? Data { get; init; }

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

#region CustomerSupport - Incidentes

/// <summary>
/// DTO que representa un incidente obtenido de CustomerSupport API (endpoint /api/CustomerSupport/incident)
/// </summary>
public record IncidenteCustomerSupportDto
{
    /// <summary>
    /// Título del incidente (la API devuelve "titule" en el JSON)
    /// </summary>
    [JsonPropertyName("titule")]
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// Estado del incidente
    /// </summary>
    [JsonPropertyName("status")]
    public string Status { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de notificación (formato ISO 8601)
    /// </summary>
    [JsonPropertyName("notification_date")]
    public string NotificationDate { get; init; } = string.Empty;

    /// <summary>
    /// Fecha del incidente (formato ISO 8601)
    /// </summary>
    [JsonPropertyName("incident_date")]
    public string IncidentDate { get; init; } = string.Empty;

    /// <summary>
    /// Número de incidente (API puede devolver como número)
    /// </summary>
    [JsonPropertyName("incident_number")]
    public double IncidentNumber { get; init; }

    /// <summary>
    /// ID de la compañía (API puede devolver 8 o 8.0)
    /// </summary>
    [JsonPropertyName("company_id")]
    public double CompanyId { get; init; }

    /// <summary>
    /// Nombre de la compañía
    /// </summary>
    [JsonPropertyName("company_name")]
    public string CompanyName { get; init; } = string.Empty;

    /// <summary>
    /// ID del plan (API puede devolver 1 o 1.0)
    /// </summary>
    [JsonPropertyName("plan_id")]
    public double PlanId { get; init; }

    /// <summary>
    /// Nombre del plan
    /// </summary>
    [JsonPropertyName("plan_name")]
    public string PlanName { get; init; } = string.Empty;

    /// <summary>
    /// Observación del incidente
    /// </summary>
    [JsonPropertyName("observation")]
    public string Observation { get; init; } = string.Empty;

    /// <summary>
    /// Operador que registró el incidente
    /// </summary>
    [JsonPropertyName("operator")]
    public string Operator { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de entrada (formato ISO 8601)
    /// </summary>
    [JsonPropertyName("entry_date")]
    public string EntryDate { get; init; } = string.Empty;
}

/// <summary>
/// DTO que representa la respuesta completa de la API de incidentes de CustomerSupport (endpoint devuelve "status" y "data")
/// </summary>
public record IncidentesCustomerSupportRespuesta
{
    /// <summary>
    /// Indica si la operación fue exitosa (API devuelve "status")
    /// </summary>
    [JsonPropertyName("status")]
    public bool Status { get; init; }

    /// <summary>
    /// Lista de incidentes (API devuelve "data")
    /// </summary>
    [JsonPropertyName("data")]
    public List<IncidenteCustomerSupportDto>? Data { get; init; }

    /// <summary>
    /// Información de error si existe
    /// </summary>
    public ErrorCustomerSupportDto? Error { get; init; }

    /// <summary>
    /// Mensaje de la respuesta
    /// </summary>
    public string? Message { get; init; }
}

#endregion

#region CustomerSupport - Control de calidad

/// <summary>
/// DTO que representa un registro de control de calidad de CustomerSupport API (endpoint /api/CustomerSupport/qualityControl)
/// </summary>
public record ControlCalidadCustomerSupportDto
{
    /// <summary>
    /// Título (la API devuelve "titule" en el JSON)
    /// </summary>
    [JsonPropertyName("titule")]
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// ID de la compañía (API puede devolver 8.0 como float)
    /// </summary>
    [JsonPropertyName("company_id")]
    public double CompanyId { get; init; }

    /// <summary>
    /// Nombre de la compañía
    /// </summary>
    [JsonPropertyName("company_name")]
    public string CompanyName { get; init; } = string.Empty;

    /// <summary>
    /// ID del plan (API puede devolver 1.0 como float)
    /// </summary>
    [JsonPropertyName("plan_id")]
    public double PlanId { get; init; }

    /// <summary>
    /// Nombre del plan
    /// </summary>
    [JsonPropertyName("plan_name")]
    public string PlanName { get; init; } = string.Empty;

    /// <summary>
    /// Operador
    /// </summary>
    [JsonPropertyName("operator")]
    public string Operator { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de entrada (formato ISO 8601)
    /// </summary>
    [JsonPropertyName("entry_date")]
    public string EntryDate { get; init; } = string.Empty;

    /// <summary>
    /// Observación
    /// </summary>
    [JsonPropertyName("observation")]
    public string Observation { get; init; } = string.Empty;

    /// <summary>
    /// Lista de manejos (handlings)
    /// </summary>
    [JsonPropertyName("handlings")]
    public List<ControlCalidadHandlingDto> Handlings { get; init; } = new();

    /// <summary>
    /// Lista de detalles
    /// </summary>
    [JsonPropertyName("detail")]
    public List<ControlCalidadDetailDto> Detail { get; init; } = new();

    /// <summary>
    /// Lista de encuestas
    /// </summary>
    [JsonPropertyName("survey")]
    public List<ControlCalidadSurveyDto> Survey { get; init; } = new();
}

/// <summary>
/// DTO de manejo (handling) dentro de control de calidad
/// </summary>
public record ControlCalidadHandlingDto
{
    /// <summary>
    /// Fecha del manejo (formato ISO 8601)
    /// </summary>
    [JsonPropertyName("handling_date")]
    public string HandlingDate { get; init; } = string.Empty;

    /// <summary>
    /// Operador
    /// </summary>
    [JsonPropertyName("operator")]
    public string Operator { get; init; } = string.Empty;

    /// <summary>
    /// Observación
    /// </summary>
    [JsonPropertyName("observation")]
    public string Observation { get; init; } = string.Empty;

    /// <summary>
    /// Teléfono
    /// </summary>
    [JsonPropertyName("phone")]
    public string Phone { get; init; } = string.Empty;
}

/// <summary>
/// DTO de detalle dentro de control de calidad
/// </summary>
public record ControlCalidadDetailDto
{
    /// <summary>
    /// ID de la compañía (API puede devolver como float)
    /// </summary>
    [JsonPropertyName("company_id")]
    public double CompanyId { get; init; }

    /// <summary>
    /// Nombre de la compañía
    /// </summary>
    [JsonPropertyName("company_name")]
    public string CompanyName { get; init; } = string.Empty;

    /// <summary>
    /// ID del plan (API puede devolver como float)
    /// </summary>
    [JsonPropertyName("plan_id")]
    public double PlanId { get; init; }

    /// <summary>
    /// Nombre del plan
    /// </summary>
    [JsonPropertyName("plan_name")]
    public string PlanName { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de cita (formato ISO 8601)
    /// </summary>
    [JsonPropertyName("appointment_date")]
    public string AppointmentDate { get; init; } = string.Empty;

    /// <summary>
    /// Paciente
    /// </summary>
    [JsonPropertyName("patient")]
    public string Patient { get; init; } = string.Empty;

    /// <summary>
    /// Parentesco
    /// </summary>
    [JsonPropertyName("relationship")]
    public string Relationship { get; init; } = string.Empty;

    /// <summary>
    /// Tipo de especialidad
    /// </summary>
    [JsonPropertyName("specialty_type")]
    public string SpecialtyType { get; init; } = string.Empty;

    /// <summary>
    /// Especialidad
    /// </summary>
    [JsonPropertyName("specialty")]
    public string Specialty { get; init; } = string.Empty;

    /// <summary>
    /// Ciudad
    /// </summary>
    [JsonPropertyName("ciudad")]
    public string Ciudad { get; init; } = string.Empty;

    /// <summary>
    /// Clínica
    /// </summary>
    [JsonPropertyName("clinic")]
    public string Clinic { get; init; } = string.Empty;

    /// <summary>
    /// Doctor
    /// </summary>
    [JsonPropertyName("doctor")]
    public string Doctor { get; init; } = string.Empty;

    /// <summary>
    /// Observación
    /// </summary>
    [JsonPropertyName("observation")]
    public string Observation { get; init; } = string.Empty;
}

/// <summary>
/// DTO de encuesta dentro de control de calidad
/// </summary>
public record ControlCalidadSurveyDto
{
    /// <summary>
    /// Título (la API devuelve "titule" en el JSON)
    /// </summary>
    [JsonPropertyName("titule")]
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// ID de la compañía (API puede devolver como float)
    /// </summary>
    [JsonPropertyName("company_id")]
    public double CompanyId { get; init; }

    /// <summary>
    /// Nombre de la compañía
    /// </summary>
    [JsonPropertyName("company_name")]
    public string CompanyName { get; init; } = string.Empty;

    /// <summary>
    /// ID del plan (API puede devolver como float)
    /// </summary>
    [JsonPropertyName("plan_id")]
    public double PlanId { get; init; }

    /// <summary>
    /// Nombre del plan
    /// </summary>
    [JsonPropertyName("plan_name")]
    public string PlanName { get; init; } = string.Empty;

    /// <summary>
    /// Identificación
    /// </summary>
    [JsonPropertyName("identification")]
    public string Identification { get; init; } = string.Empty;

    /// <summary>
    /// Nombre completo
    /// </summary>
    [JsonPropertyName("full_name")]
    public string FullName { get; init; } = string.Empty;

    /// <summary>
    /// Teléfono
    /// </summary>
    [JsonPropertyName("phone")]
    public string Phone { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de encuesta (formato ISO 8601)
    /// </summary>
    [JsonPropertyName("survey_date")]
    public string SurveyDate { get; init; } = string.Empty;

    /// <summary>
    /// Preguntas y respuestas
    /// </summary>
    [JsonPropertyName("questions")]
    public List<ControlCalidadQuestionDto> Questions { get; init; } = new();
}

/// <summary>
/// DTO de pregunta/respuesta en encuesta de control de calidad
/// </summary>
public record ControlCalidadQuestionDto
{
    /// <summary>
    /// Pregunta
    /// </summary>
    [JsonPropertyName("question")]
    public string Question { get; init; } = string.Empty;

    /// <summary>
    /// Respuesta
    /// </summary>
    [JsonPropertyName("answer")]
    public string Answer { get; init; } = string.Empty;
}

/// <summary>
/// DTO que representa la respuesta completa de la API de control de calidad de CustomerSupport
/// (endpoint devuelve "status" y "data" en minúsculas)
/// </summary>
public record ControlCalidadCustomerSupportRespuesta
{
    /// <summary>
    /// Indica si la operación fue exitosa (API devuelve "status")
    /// </summary>
    [JsonPropertyName("status")]
    public bool Status { get; init; }

    /// <summary>
    /// Lista de registros de control de calidad (API devuelve "data")
    /// </summary>
    [JsonPropertyName("data")]
    public List<ControlCalidadCustomerSupportDto>? Data { get; init; }

    /// <summary>
    /// Información de error si existe
    /// </summary>
    public ErrorCustomerSupportDto? Error { get; init; }

    /// <summary>
    /// Mensaje de la respuesta
    /// </summary>
    public string? Message { get; init; }
}

#endregion

#region CustomerSupport - Citas (appointment)

/// <summary>
/// DTO que representa una cita de CustomerSupport API (endpoint /api/CustomerSupport/appointment)
/// </summary>
public record CitaCustomerSupportDto
{
    /// <summary>
    /// Título
    /// </summary>
    [JsonPropertyName("title")]
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// Nombre del paciente
    /// </summary>
    [JsonPropertyName("patient_name")]
    public string PatientName { get; init; } = string.Empty;

    /// <summary>
    /// Parentesco del paciente
    /// </summary>
    [JsonPropertyName("relationship_patient")]
    public string RelationshipPatient { get; init; } = string.Empty;

    /// <summary>
    /// ID de la compañía
    /// </summary>
    [JsonPropertyName("company_id")]
    public int CompanyId { get; init; }

    /// <summary>
    /// ID del plan
    /// </summary>
    [JsonPropertyName("plan_id")]
    public int PlanId { get; init; }

    /// <summary>
    /// Nombre de la compañía
    /// </summary>
    [JsonPropertyName("company_name")]
    public string CompanyName { get; init; } = string.Empty;

    /// <summary>
    /// Nombre del plan
    /// </summary>
    [JsonPropertyName("plan_name")]
    public string PlanName { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de la cita (formato ISO 8601)
    /// </summary>
    [JsonPropertyName("appointment_date")]
    public string AppointmentDate { get; init; } = string.Empty;

    /// <summary>
    /// Nombre de la especialidad
    /// </summary>
    [JsonPropertyName("specialty_name")]
    public string SpecialtyName { get; init; } = string.Empty;

    /// <summary>
    /// Ciudad
    /// </summary>
    [JsonPropertyName("city")]
    public string City { get; init; } = string.Empty;

    /// <summary>
    /// Clínica
    /// </summary>
    [JsonPropertyName("clinic")]
    public string Clinic { get; init; } = string.Empty;

    /// <summary>
    /// Doctor
    /// </summary>
    [JsonPropertyName("doctor")]
    public string Doctor { get; init; } = string.Empty;

    /// <summary>
    /// Usuario
    /// </summary>
    [JsonPropertyName("user")]
    public string User { get; init; } = string.Empty;

    /// <summary>
    /// Fecha del evento (formato ISO 8601)
    /// </summary>
    [JsonPropertyName("event_date")]
    public string EventDate { get; init; } = string.Empty;

    /// <summary>
    /// Tipo de especialidad
    /// </summary>
    [JsonPropertyName("specialty_type")]
    public string SpecialtyType { get; init; } = string.Empty;

    /// <summary>
    /// Estado de la cita
    /// </summary>
    [JsonPropertyName("status")]
    public string Status { get; init; } = string.Empty;

    /// <summary>
    /// Nombre del beneficio de promoción
    /// </summary>
    [JsonPropertyName("promotion_benefit_name")]
    public string PromotionBenefitName { get; init; } = string.Empty;
}

/// <summary>
/// DTO que representa la respuesta completa de la API de citas de CustomerSupport
/// </summary>
public record CitasCustomerSupportRespuesta
{
    /// <summary>
    /// Indica si la operación fue exitosa
    /// </summary>
    public bool Status { get; init; }

    /// <summary>
    /// Lista de citas
    /// </summary>
    public List<CitaCustomerSupportDto>? Data { get; init; }

    /// <summary>
    /// Información de error si existe
    /// </summary>
    public ErrorCustomerSupportDto? Error { get; init; }

    /// <summary>
    /// Mensaje de la respuesta
    /// </summary>
    public string? Message { get; init; }
}

#endregion

#region CustomerSupport - Atención al cliente (customerService)

/// <summary>
/// DTO que representa una gestión de atención al cliente de CustomerSupport API (endpoint /api/CustomerSupport/customerService)
/// La API devuelve "titule"; company_name, plan_name, observation pueden ser null.
/// </summary>
public record CustomerServiceCustomerSupportDto
{
    /// <summary>
    /// Título de la gestión (API devuelve "titule")
    /// </summary>
    [JsonPropertyName("titule")]
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// ID de la compañía (puede ser 0)
    /// </summary>
    [JsonPropertyName("company_id")]
    public double CompanyId { get; init; }

    /// <summary>
    /// Nombre de la compañía (puede ser null)
    /// </summary>
    [JsonPropertyName("company_name")]
    public string? CompanyName { get; init; }

    /// <summary>
    /// ID del plan (puede ser 0)
    /// </summary>
    [JsonPropertyName("plan_id")]
    public double PlanId { get; init; }

    /// <summary>
    /// Nombre del plan (puede ser null)
    /// </summary>
    [JsonPropertyName("plan_name")]
    public string? PlanName { get; init; }

    /// <summary>
    /// Fecha de la gestión (formato ISO 8601)
    /// </summary>
    [JsonPropertyName("entry_date")]
    public string EntryDate { get; init; } = string.Empty;

    /// <summary>
    /// Observación (puede ser null)
    /// </summary>
    [JsonPropertyName("observation")]
    public string? Observation { get; init; }

    /// <summary>
    /// Operador
    /// </summary>
    [JsonPropertyName("operator")]
    public string Operator { get; init; } = string.Empty;
}

/// <summary>
/// DTO que representa la respuesta completa de la API de atención al cliente (customerService) de CustomerSupport (endpoint devuelve "status" y "data")
/// </summary>
public record CustomerServiceCustomerSupportRespuesta
{
    /// <summary>
    /// Indica si la operación fue exitosa (API devuelve "status")
    /// </summary>
    [JsonPropertyName("status")]
    public bool Status { get; init; }

    /// <summary>
    /// Lista de gestiones de atención al cliente (API devuelve "data")
    /// </summary>
    [JsonPropertyName("data")]
    public List<CustomerServiceCustomerSupportDto>? Data { get; init; }

    /// <summary>
    /// Información de error si existe
    /// </summary>
    public ErrorCustomerSupportDto? Error { get; init; }

    /// <summary>
    /// Mensaje de la respuesta
    /// </summary>
    public string? Message { get; init; }
}

#endregion

#region CustomerSupport - Campaña de bienvenida (welcomeCampaign)

/// <summary>
/// DTO de pregunta/respuesta dentro de la encuesta de campaña de bienvenida (welcomeCampaign)
/// </summary>
public record WelcomeCampaignSurveyQuestionDto
{
    /// <summary>
    /// Texto de la pregunta
    /// </summary>
    [JsonPropertyName("question")]
    public string Question { get; init; } = string.Empty;

    /// <summary>
    /// Texto de la respuesta
    /// </summary>
    [JsonPropertyName("answer")]
    public string Answer { get; init; } = string.Empty;
}

/// <summary>
/// DTO de ítem de encuesta dentro de una gestión de campaña de bienvenida (survey[] en welcomeCampaign)
/// </summary>
public record WelcomeCampaignSurveyItemDto
{
    /// <summary>
    /// Título (la API devuelve "titule")
    /// </summary>
    [JsonPropertyName("titule")]
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// ID de la compañía
    /// </summary>
    [JsonPropertyName("company_id")]
    public double CompanyId { get; init; }

    /// <summary>
    /// Nombre de la compañía
    /// </summary>
    [JsonPropertyName("company_name")]
    public string CompanyName { get; init; } = string.Empty;

    /// <summary>
    /// ID del plan
    /// </summary>
    [JsonPropertyName("plan_id")]
    public double PlanId { get; init; }

    /// <summary>
    /// Nombre del plan
    /// </summary>
    [JsonPropertyName("plan_name")]
    public string PlanName { get; init; } = string.Empty;

    /// <summary>
    /// Identificación del cliente
    /// </summary>
    [JsonPropertyName("identification")]
    public string Identification { get; init; } = string.Empty;

    /// <summary>
    /// Nombre completo
    /// </summary>
    [JsonPropertyName("full_name")]
    public string FullName { get; init; } = string.Empty;

    /// <summary>
    /// Teléfono
    /// </summary>
    [JsonPropertyName("phone")]
    public string Phone { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de la encuesta (formato ISO 8601)
    /// </summary>
    [JsonPropertyName("survey_date")]
    public string SurveyDate { get; init; } = string.Empty;

    /// <summary>
    /// Preguntas y respuestas de la encuesta
    /// </summary>
    [JsonPropertyName("questions")]
    public List<WelcomeCampaignSurveyQuestionDto> Questions { get; init; } = new();
}

/// <summary>
/// DTO que representa una gestión de campaña de bienvenida de CustomerSupport API (endpoint /api/CustomerSupport/welcomeCampaign)
/// </summary>
public record WelcomeCampaignCustomerSupportDto
{
    /// <summary>
    /// Título de la gestión (la API externa devuelve "titule" en el JSON)
    /// </summary>
    [JsonPropertyName("titule")]
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// Estado de la campaña (ej. GESTIONADO)
    /// </summary>
    [JsonPropertyName("campaign_status")]
    public string? CampaignStatus { get; init; }

    /// <summary>
    /// ID de la compañía (API puede devolver 8 o 8.0)
    /// </summary>
    [JsonPropertyName("company_id")]
    public double CompanyId { get; init; }

    /// <summary>
    /// Nombre de la compañía
    /// </summary>
    [JsonPropertyName("company_name")]
    public string CompanyName { get; init; } = string.Empty;

    /// <summary>
    /// ID del plan (API puede devolver 1 o 1.0)
    /// </summary>
    [JsonPropertyName("plan_id")]
    public double PlanId { get; init; }

    /// <summary>
    /// Nombre del plan
    /// </summary>
    [JsonPropertyName("plan_name")]
    public string PlanName { get; init; } = string.Empty;

    /// <summary>
    /// Tipo de gestión (ej. CALL CENTER, Correo electrónico)
    /// </summary>
    [JsonPropertyName("type")]
    public string? Type { get; init; }

    /// <summary>
    /// Operador
    /// </summary>
    [JsonPropertyName("operator")]
    public string Operator { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de la gestión (formato ISO 8601)
    /// </summary>
    [JsonPropertyName("entry_date")]
    public string EntryDate { get; init; } = string.Empty;

    /// <summary>
    /// Teléfono asociado a la gestión
    /// </summary>
    [JsonPropertyName("phone")]
    public string? Phone { get; init; }

    /// <summary>
    /// Correo electrónico asociado a la gestión (puede ser null)
    /// </summary>
    [JsonPropertyName("email")]
    public string? Email { get; init; }

    /// <summary>
    /// Observación
    /// </summary>
    [JsonPropertyName("observation")]
    public string Observation { get; init; } = string.Empty;

    /// <summary>
    /// Lista de ítems de encuesta (preguntas y respuestas de la campaña de bienvenida)
    /// </summary>
    [JsonPropertyName("survey")]
    public List<WelcomeCampaignSurveyItemDto> Survey { get; init; } = new();
}

/// <summary>
/// DTO que representa la respuesta completa de la API de campaña de bienvenida (welcomeCampaign) de CustomerSupport (endpoint devuelve "status" y "data")
/// </summary>
public record WelcomeCampaignCustomerSupportRespuesta
{
    /// <summary>
    /// Indica si la operación fue exitosa (API devuelve "status")
    /// </summary>
    [JsonPropertyName("status")]
    public bool Status { get; init; }

    /// <summary>
    /// Lista de gestiones de campaña de bienvenida (API devuelve "data")
    /// </summary>
    [JsonPropertyName("data")]
    public List<WelcomeCampaignCustomerSupportDto>? Data { get; init; }

    /// <summary>
    /// Lista de gestiones (alternativa: API puede devolver "registros" en lugar de "data")
    /// </summary>
    [JsonPropertyName("registros")]
    public List<WelcomeCampaignCustomerSupportDto>? Registros { get; init; }

    /// <summary>
    /// Información de error si existe
    /// </summary>
    public ErrorCustomerSupportDto? Error { get; init; }

    /// <summary>
    /// Mensaje de la respuesta
    /// </summary>
    public string? Message { get; init; }
}

#endregion
