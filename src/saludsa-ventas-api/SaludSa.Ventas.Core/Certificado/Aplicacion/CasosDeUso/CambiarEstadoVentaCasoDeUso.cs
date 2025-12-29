using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para cambiar el estado de una venta
/// </summary>
public class CambiarEstadoVentaCasoDeUso : ICambiarEstadoVentaCasoDeUso
{
    private readonly IServicioVenta _servicioVenta;
    private readonly ILogger<CambiarEstadoVentaCasoDeUso> _logger;

    public CambiarEstadoVentaCasoDeUso(
        IServicioVenta servicioVenta,
        ILogger<CambiarEstadoVentaCasoDeUso> logger)
    {
        _servicioVenta = servicioVenta;
        _logger = logger;
    }

    public async Task<Resultado<CambiarEstadoVentaResponse>> EjecutarAsync(
        CambiarEstadoVentaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Iniciando cambio de estado de Venta {VentaId} a {NuevoEstado} por Usuario {UsuarioId}",
                request.VentaId,
                request.NuevoEstado,
                request.UsuarioId);

            // 1️⃣ Obtener estado actual
            var estadoActual = await _servicioVenta.ObtenerEstadoActualAsync(
                request.VentaId,
                cancellationToken);

            if (estadoActual == null)
            {
                return Resultado<CambiarEstadoVentaResponse>.Fallo(
                    $"La venta {request.VentaId} no existe");
            }

            // 2️⃣ Validar transición de estado
            if (!EsCambioEstadoValido(estadoActual.EstadoActual, request.NuevoEstado))
            {
                return Resultado<CambiarEstadoVentaResponse>.Fallo(
                    $"No es válido cambiar el estado de {estadoActual.EstadoActual} a {request.NuevoEstado}");
            }

            // 3️⃣ Actualizar estado
            var actualizado = await _servicioVenta.ActualizarEstadoAsync(
                request.VentaId,
                request.NuevoEstado,
                request.UsuarioId,
                request.Observacion,
                cancellationToken);

            if (!actualizado)
            {
                return Resultado<CambiarEstadoVentaResponse>.Fallo(
                    "No se pudo actualizar el estado de la venta");
            }

            var response = new CambiarEstadoVentaResponse
            {
                VentaId = request.VentaId,
                EstadoAnterior = estadoActual.EstadoActual,
                EstadoActual = request.NuevoEstado,
                FechaCambio = DateTime.UtcNow
            };

            _logger.LogInformation(
                "Estado de venta {VentaId} actualizado de {EstadoAnterior} a {EstadoActual}",
                response.VentaId,
                response.EstadoAnterior,
                response.EstadoActual);

            return Resultado<CambiarEstadoVentaResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error al cambiar estado de la venta {VentaId}",
                request.VentaId);

            return Resultado<CambiarEstadoVentaResponse>.Fallo(
                $"Error al cambiar estado de la venta: {ex.Message}");
        }
    }

    private bool EsCambioEstadoValido(string estadoActual, string nuevoEstado)
    {
        // Reglas de negocio explícitas
        return estadoActual switch
        {
            "PENDIENTE" => nuevoEstado is "ACEPTADA" or "RECHAZADA",
            "ACEPTADA" => false,
            "RECHAZADA" => false,
            "CANCELADA" => false,
            _ => false
        };
    }
}
