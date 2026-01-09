using System;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;

public record AgregarMetodoPagoResponse
{
    public int Id { get; init; }
    public string Tipo { get; init; } = string.Empty;
    public bool Activo { get; init; }
    public DateTime FechaCreacion { get; init; }
}
