using System;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;

public record ActualizarMetodoPagoClienteResponse
{
    public Guid IdMetodosPago { get; init; }
    public DateTime FechaModificacion { get; init; }
}
