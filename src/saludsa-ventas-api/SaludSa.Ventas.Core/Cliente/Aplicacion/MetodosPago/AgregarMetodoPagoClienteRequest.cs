using System;
using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;

public record AgregarMetodoPagoClienteRequest
{
    public Guid IdClientes { get; init; }
    public string IdCatTipoMetodoPago { get; init; } = string.Empty;
    public string UsuarioCreacion { get; init; } = string.Empty;
    public string? Observaciones { get; init; }
    
    // Datos de tarjeta de crédito (opcional si Tipo es "TARJETA_CREDITO")
    public TarjetaCreditoRequest? TarjetaCredito { get; init; }
    
    // Datos de transferencia bancaria (opcional si Tipo es "TRANSFERENCIA_BANCARIA")
    public TransferenciaBancariaRequest? TransferenciaBancaria { get; init; }
}
