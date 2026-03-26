using System;
using System.Collections.Generic;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

public record ConsultarVentasRealizadasResponse
{
    public required List<VentaRealizadaDto> Ventas { get; init; }
}

public record VentaRealizadaDto
{
    public Guid VentaId { get; init; }
    public int UsuarioId { get; init; }
    public string Estado { get; init; } = "REALIZADA";
    public DateTime? FechaCreacion { get; init; }
    public DateTime FechaRealizacion { get; init; }
    public decimal Monto { get; init; }
    public string Producto { get; init; } = string.Empty;
    public string Canal { get; init; } = string.Empty;
    public string NumeroOperacion { get; init; } = string.Empty;
}