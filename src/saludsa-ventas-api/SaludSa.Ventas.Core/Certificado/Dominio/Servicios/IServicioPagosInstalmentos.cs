using System.Text.Json.Serialization;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Servicio para obtener pagos e instalmentos desde una API externa
/// </summary>
public interface IServicioPagosInstalmentos
{
    /// <summary>
    /// Obtiene los pagos e instalmentos de un contrato desde la API externa
    /// </summary>
    /// <param name="idContrato">ID del contrato (número de contrato)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Datos de pagos e instalmentos o null si hay error</returns>
    Task<PagosInstalmentosExternoDto?> ObtenerPagosInstalmentosAsync(
        string idContrato,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// DTO que representa los datos de pagos e instalmentos obtenidos de la API externa
/// </summary>
public record PagosInstalmentosExternoDto
{
    /// <summary>
    /// Total de pagos
    /// </summary>
    [JsonPropertyName("total")]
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
    [JsonPropertyName("installments")]
    public List<InstalmentoExternoDto> Installments { get; init; } = new();
}

/// <summary>
/// DTO que representa un instalmento (cuota de pago) obtenido de la API externa
/// </summary>
public record InstalmentoExternoDto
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
