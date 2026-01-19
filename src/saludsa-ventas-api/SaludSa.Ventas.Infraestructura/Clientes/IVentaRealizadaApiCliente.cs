using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Infraestructura.Clientes;

public interface IVentaRealizadaApiCliente
{
    Task<IEnumerable<VentaRealizadaApiDto>> ObtenerAsync(
        int usuarioId,
        CancellationToken cancellationToken);
}

public class VentaRealizadaApiDto
{
    public Guid VentaId { get; init; }
    public int UsuarioId { get; init; }

    public string Estado { get; init; } = string.Empty;
    public DateTime FechaCreacion { get; init; }
    public DateTime FechaRealizacion { get; init; }

    public string Producto { get; init; } = string.Empty;
    public string Canal { get; init; } = string.Empty;

    public string NumeroOperacion { get; init; } = string.Empty;

    public decimal Monto { get; init; }
}
