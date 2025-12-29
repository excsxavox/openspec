using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Core.Certificado.Dominio.Puertos;

using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Core.Certificado.Dominio.Puertos;

namespace SaludSa.Ventas.Infraestructura.Clientes;

public class VentasApiCliente : IVentasApiCliente
{
    private readonly ILogger<VentasApiCliente> _logger;

    // Simulación de almacenamiento en memoria
    private static readonly Dictionary<int, VentaEstadoActual> _ventas = new()
    {
        {
            101,
            new VentaEstadoActual
            {
                VentaId = 101,
                EstadoActual = "PENDIENTE",
                FechaCambio = DateTime.UtcNow.AddDays(-2),
                EstadoAnterior = null
            }
        }
    };

    public VentasApiCliente(ILogger<VentasApiCliente> logger)
    {
        _logger = logger;
    }

    // =========================
    // CONSULTA DE ESTADO
    // =========================
    public Task<VentaEstadoActual?> ObtenerEstadoVentaAsync(
        int ventaId,
        CancellationToken cancellationToken)
    {
        _ventas.TryGetValue(ventaId, out var estado);

        if (estado == null)
        {
            _logger.LogWarning(
                "Venta {VentaId} no encontrada",
                ventaId);
        }

        return Task.FromResult(estado);
    }

    // =========================
    // ACTUALIZACIÓN DE ESTADO
    // =========================
    public Task<bool> ActualizarEstadoVentaAsync(
        int ventaId,
        string nuevoEstado,
        int usuarioId,
        string? observacion,
        CancellationToken cancellationToken)
    {
        if (!_ventas.TryGetValue(ventaId, out var estadoActual))
        {
            _logger.LogWarning(
                "No se pudo actualizar la venta {VentaId}, no existe",
                ventaId);

            return Task.FromResult(false);
        }

        var estadoAnterior = estadoActual.EstadoActual;

        estadoActual.EstadoAnterior = estadoAnterior;
        estadoActual.EstadoActual = nuevoEstado;
        estadoActual.FechaCambio = DateTime.UtcNow;

        _logger.LogInformation(
            "Venta {VentaId} cambió de estado {EstadoAnterior} -> {NuevoEstado} por usuario {UsuarioId}. Obs: {Obs}",
            ventaId,
            estadoAnterior,
            nuevoEstado,
            usuarioId,
            observacion);

        return Task.FromResult(true);
    }
}
