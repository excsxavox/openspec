namespace SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;

/// <summary>
/// Request para datos de tarjeta de crédito
/// Compartido entre MétodosPago de Ventas y Clientes
/// </summary>
public record TarjetaCreditoRequest
{
    public string NumeroTarjeta { get; init; } = string.Empty;
    public string TitularTarjeta { get; init; } = string.Empty;
    public string FechaExpiracion { get; init; } = string.Empty;
    public string TipoTarjeta { get; init; } = string.Empty; // "VISA", "MASTERCARD", etc.
    /// <summary>
    /// Últimos 4 dígitos de la tarjeta sin cifrar (enviados desde el frontend)
    /// </summary>
    public string? Ultimos4Digitos { get; init; }
}

/// <summary>
/// Request para datos de transferencia bancaria
/// Compartido entre MétodosPago de Ventas y Clientes
/// </summary>
public record TransferenciaBancariaRequest
{
    public string NombreBanco { get; init; } = string.Empty;
    public string NumeroCuenta { get; init; } = string.Empty;
    public string TipoCuenta { get; init; } = string.Empty; // "AHORROS", "CORRIENTE", etc.
    /// <summary>
    /// Últimos 4 dígitos de la cuenta sin cifrar (enviados desde el frontend)
    /// </summary>
    public string? Ultimos4Digitos { get; init; }
}
