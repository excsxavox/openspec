using SaludSa.Ventas.Infraestructura.Clientes;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

public class VentaRealizadaApiCliente : IVentaRealizadaApiCliente
{
	public Task<IEnumerable<VentaRealizadaApiDto>> ObtenerAsync(
		int usuarioId,
		CancellationToken cancellationToken)
	{
		var mock = new List<VentaRealizadaApiDto>
		{
			new()
			{
				VentaId = 201,
				Estado = "REALIZADA",
				FechaRealizacion = DateTime.UtcNow.AddDays(-9),
				Monto = 220.00m
			}
		};

		return Task.FromResult<IEnumerable<VentaRealizadaApiDto>>(mock);
	}
}
