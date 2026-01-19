namespace SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;

public record ConsultarMetodosPagoRequest
{
    public Guid IdVentas { get; init; }
}
