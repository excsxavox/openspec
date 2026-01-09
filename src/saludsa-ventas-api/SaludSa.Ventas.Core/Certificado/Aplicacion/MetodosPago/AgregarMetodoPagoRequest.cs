using System;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;

public record AgregarMetodoPagoRequest
{
    public Guid IdCompania { get; init; }
    public int IdClienteTipo { get; init; }
    public string Tipo { get; init; } = string.Empty; // "TARJETA_CREDITO" o "TRANSFERENCIA_BANCARIA"
    public string UsuarioCreacion { get; init; } = string.Empty;
    
    // Datos de tarjeta de crédito (opcional si Tipo es "TARJETA_CREDITO")
    public TarjetaCreditoRequest? TarjetaCredito { get; init; }
    
    // Datos de transferencia bancaria (opcional si Tipo es "TRANSFERENCIA_BANCARIA")
    public TransferenciaBancariaRequest? TransferenciaBancaria { get; init; }
}

public record TarjetaCreditoRequest
{
    public string NumeroTarjeta { get; init; } = string.Empty;
    public string TitularTarjeta { get; init; } = string.Empty;
    public string FechaExpiracion { get; init; } = string.Empty;
    public string TipoTarjeta { get; init; } = string.Empty; // "VISA", "MASTERCARD", etc.
}

public record TransferenciaBancariaRequest
{
    public string NombreBanco { get; init; } = string.Empty;
    public string NumeroCuenta { get; init; } = string.Empty;
    public string TipoCuenta { get; init; } = string.Empty; // "AHORROS", "CORRIENTE", etc.
}
