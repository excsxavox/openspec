using System;
using System.Collections.Generic;
using System.Text.Json;
using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;

public record MetodoPagoClienteDto
{
    public Guid IdMetodosPago { get; init; }
    public Guid IdClientes { get; init; }
    public string IdCatTipoMetodoPago { get; init; } = string.Empty;
    public string InformacionMetodoPago { get; init; } = string.Empty;
    public string? Observaciones { get; init; }
    public bool Activo { get; init; }
    public DateTime? FechaCreacion { get; init; }
    public TarjetaCreditoClienteDto? TarjetaCredito { get; init; }
    public TransferenciaBancariaClienteDto? TransferenciaBancaria { get; init; }
}

/// <summary>
/// Datos de tarjeta de crédito para métodos de pago de cliente
/// </summary>
public record TarjetaCreditoClienteDto
{
    public string NumeroTarjeta { get; init; } = string.Empty;
    public string TitularTarjeta { get; init; } = string.Empty;
    public string FechaExpiracion { get; init; } = string.Empty;
    public string TipoTarjeta { get; init; } = string.Empty;
    /// <summary>
    /// Últimos 4 dígitos de la tarjeta sin cifrar para mostrar al usuario
    /// </summary>
    public string Ultimos4Digitos { get; init; } = string.Empty;
}

/// <summary>
/// Datos de transferencia bancaria para métodos de pago de cliente
/// </summary>
public record TransferenciaBancariaClienteDto
{
    public string NombreBanco { get; init; } = string.Empty;
    public string NumeroCuenta { get; init; } = string.Empty;
    public string TipoCuenta { get; init; } = string.Empty;
    /// <summary>
    /// Últimos 4 dígitos de la cuenta sin cifrar para mostrar al usuario
    /// </summary>
    public string Ultimos4Digitos { get; init; } = string.Empty;
}
