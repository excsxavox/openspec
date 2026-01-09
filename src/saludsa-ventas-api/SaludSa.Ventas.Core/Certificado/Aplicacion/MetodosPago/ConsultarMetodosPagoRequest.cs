namespace SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;

public record ConsultarMetodosPagoRequest
{
    public int ClienteId { get; init; }
}
