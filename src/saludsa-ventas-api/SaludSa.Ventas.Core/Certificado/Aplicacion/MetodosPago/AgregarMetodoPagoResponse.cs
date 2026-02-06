using System;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;

public record AgregarMetodoPagoResponse
{
    public Guid IdMetodosPago { get; init; }
    public Guid IdVentas { get; init; }
    public string IdCatTipoMetodoPago { get; init; } = string.Empty;
    public bool Activo { get; init; }
    public DateTime? FechaCreacion { get; init; }
}
