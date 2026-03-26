using System;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;

public record EliminarMetodoPagoResponse
{
    public Guid IdMetodosPago { get; init; }
    public DateTime FechaEliminacion { get; init; }
}
