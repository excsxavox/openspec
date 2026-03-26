using System;
using System.Collections.Generic;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

public record ConsultarVentasPendientesResponse
{
    public List<VentaPendienteDto> Ventas { get; init; } = new();
}

public record VentaPendienteDto {   
    public required Guid VentaId { get; init; }
    public int UsuarioId { get; init; }
    public required string Estado { get; init; } = "PENDIENTE";
    public required DateTime? FechaCreacion { get; init; }
    public decimal Monto { get; init; }
    public string Producto { get; init; } = string.Empty;
    public string Canal { get; init; } = string.Empty;
}