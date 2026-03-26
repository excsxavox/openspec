using System;
using System.Collections.Generic;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;

public record ConsultarMetodosPagoResponse
{
    public required List<MetodoPagoDto> MetodosPago { get; init; }
}

public record MetodoPagoDto
{
    public Guid IdMetodosPago { get; init; }
    public Guid IdVentas { get; init; }
    public string IdCatTipoMetodoPago { get; init; } = string.Empty;
    public string InformacionMetodoPago { get; init; } = string.Empty;
    public string? Observaciones { get; init; }
    public bool Activo { get; init; }
    public DateTime? FechaCreacion { get; init; }
    public TarjetaCreditoDto? TarjetaCredito { get; init; }
    public TransferenciaBancariaDto? TransferenciaBancaria { get; init; }
}

public record TarjetaCreditoDto
{
    public string NumeroTarjeta { get; init; } = string.Empty;
    public string TitularTarjeta { get; init; } = string.Empty;
    public string FechaExpiracion { get; init; } = string.Empty;
    public string TipoTarjeta { get; init; } = string.Empty;
}

public record TransferenciaBancariaDto
{
    public string NombreBanco { get; init; } = string.Empty;
    public string NumeroCuenta { get; init; } = string.Empty;
    public string TipoCuenta { get; init; } = string.Empty;
}
