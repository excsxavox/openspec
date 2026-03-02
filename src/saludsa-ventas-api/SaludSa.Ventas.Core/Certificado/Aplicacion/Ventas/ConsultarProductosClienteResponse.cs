using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using SaludSa.Compartido.Utilities.JsonConverters;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Response con productos del cliente
/// </summary>
public record ConsultarProductosClienteResponse
{
    public List<ProductoClienteDto> Productos { get; init; } = new();
    public int TotalRegistros { get; init; }
}

/// <summary>
/// DTO que representa un producto (plan/póliza) del cliente
/// </summary>
public record ProductoClienteDto
{
    /// <summary>
    /// ID del producto (ID de la venta)
    /// </summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>
    /// Nombre del plan/producto
    /// </summary>
    public string Nombre { get; init; } = string.Empty;

    /// <summary>
    /// ID de la póliza (ID de la venta formateado o número de póliza si existe)
    /// </summary>
    public string IdPoliza { get; init; } = string.Empty;

    /// <summary>
    /// Número de certificado
    /// </summary>
    public string Certificado { get; init; } = string.Empty;

    /// <summary>
    /// ID del contrato en Affinity (Ventas.Ventas.IdContratoAffinity, bigint, null).
    /// Sirve para consultar pagos e instalmentos vía GET ficha-cliente/pagos?idContratoAffinity=...
    /// </summary>
    public long? IdContratoAffinity { get; init; }

    /// <summary>
    /// Tarifa con 2 decimales, sin símbolo de moneda (ej: "12.50", "12.00").
    /// </summary>
    public string Tarifa { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de cobertura hasta (formateada como "dd-MM-yyyy")
    /// </summary>
    public string FechaCoberturaHasta { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de venta (formateada como "dd-MM-yyyy")
    /// </summary>
    public string FechaVenta { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de creación (formateada como "dd-MM-yyyy")
    /// </summary>
    public string? FechaCreacion { get; init; } = string.Empty;

    /// <summary>
    /// Indica si el producto está activo
    /// </summary>
    public bool Activo { get; init; }

    /// <summary>
    /// Rol del cliente en esta venta (Titular, Contratante)
    /// </summary>
    public string Rol { get; init; } = string.Empty;

    /// <summary>
    /// Nombre de la provincia del cliente (desde catálogo)
    /// </summary>
    public string Provincia { get; init; } = string.Empty;

    /// <summary>
    /// Nombre de la ciudad del cliente (desde catálogo)
    /// </summary>
    public string Ciudad { get; init; } = string.Empty;

    /// <summary>
    /// Lista de dependientes asociados al producto
    /// </summary>
    public List<DependienteDto> Dependientes { get; init; } = new();

    /// <summary>
    /// Información de pagos e instalmentos del producto
    /// </summary>
    public PagosInstalmentosDto? Pagos { get; init; }

    /// <summary>
    /// Estado de la venta en Affinity (Ventas.Ventas.EstadoAffinity).
    /// </summary>
    public string? EstadoAffinity { get; init; }
}

/// <summary>
/// DTO que representa un dependiente asociado a un producto
/// </summary>
public record DependienteDto
{
    /// <summary>
    /// id del dependiente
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
    /// Fecha de nacimiento (acepta formato ISO 8601 al deserializar, se serializa como "dd-MM-yyyy")
    /// </summary>
    [JsonConverter(typeof(DateOnlyStringConverter))]
    public DateTime? Birthdate { get; init; }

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
/// DTO que representa información de pagos e instalmentos de un producto
/// </summary>
public record PagosInstalmentosDto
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
    public List<InstalmentoDto> Installments { get; init; } = new();
}

/// <summary>
/// DTO que representa un instalmento (cuota de pago)
/// </summary>
public record InstalmentoDto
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
    /// Fecha de vencimiento del pago (acepta formato ISO 8601 al deserializar, se serializa como "dd-MM-yyyy")
    /// </summary>
    [JsonConverter(typeof(DateOnlyStringConverter))]
    public DateTime? DateToPay { get; init; }

    /// <summary>
    /// Fecha de creación (acepta formato ISO 8601 al deserializar, se serializa como "dd-MM-yyyy")
    /// </summary>
    [JsonConverter(typeof(DateOnlyStringConverter))]
    public DateTime? CreatedDate { get; init; }

    /// <summary>
    /// Fecha de pago (acepta formato ISO 8601 al deserializar, se serializa como "dd-MM-yyyy", puede ser null si no está pagado)
    /// </summary>
    [JsonConverter(typeof(DateOnlyStringConverter))]
    public DateTime? DatePaid { get; init; }

    /// <summary>
    /// Monto de la cuota
    /// </summary>
    public decimal InstallmentAmount { get; init; }

    /// <summary>
    /// Nombre del estado del instalmento
    /// </summary>
    public string InstallmentStatusName { get; init; } = string.Empty;
}
