using System;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;

public record ActualizarMetodoPagoResponse
{
    public Guid IdMetodosPago { get; init; }
    public DateTime FechaModificacion { get; init; }
}
