using System;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;

public record AgregarMetodoPagoClienteResponse
{
    public Guid IdMetodosPago { get; init; }
    public DateTime? FechaCreacion { get; init; }
}
