using System;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;

public record EliminarMetodoPagoRequest
{
    public Guid IdMetodosPago { get; init; }
}
