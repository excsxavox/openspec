using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.Contratos;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para eliminar (lógicamente) una zonificación de venta
/// </summary>
public class EliminarZonificacionVentaCasoDeUso
{
    private readonly IZonificacionVentaRepositorio _repositorio;
    private readonly ILogger<EliminarZonificacionVentaCasoDeUso> _logger;

    public EliminarZonificacionVentaCasoDeUso(
        IZonificacionVentaRepositorio repositorio,
        ILogger<EliminarZonificacionVentaCasoDeUso> logger)
    {
        _repositorio = repositorio;
        _logger = logger;
    }

    /// <summary>
    /// Elimina lógicamente una zonificación de venta (marca como inactiva)
    /// </summary>
    public async Task<Resultado<EliminarZonificacionVentaResponse>> EjecutarAsync(
        Guid idZonificacionVenta,
        string usuarioEliminacion,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Eliminando zonificación de venta {IdZonificacionVenta}",
                idZonificacionVenta);

            var eliminado = await _repositorio.EliminarAsync(
                idZonificacionVenta,
                usuarioEliminacion,
                cancellationToken);

            if (!eliminado)
            {
                _logger.LogWarning(
                    "Zonificación de venta {IdZonificacionVenta} no encontrada para eliminar",
                    idZonificacionVenta);
                return Resultado<EliminarZonificacionVentaResponse>.Fallo(
                    $"No se encontró la zonificación de venta con ID {idZonificacionVenta}");
            }

            var response = new EliminarZonificacionVentaResponse(
                IdZonificacionVenta: idZonificacionVenta,
                Eliminado: true,
                Mensaje: "Zonificación de venta eliminada exitosamente");

            _logger.LogInformation(
                "Zonificación de venta {IdZonificacionVenta} eliminada exitosamente",
                idZonificacionVenta);

            return Resultado<EliminarZonificacionVentaResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error al eliminar zonificación de venta {IdZonificacionVenta}: {Mensaje}",
                idZonificacionVenta,
                ex.Message);
            return Resultado<EliminarZonificacionVentaResponse>.Fallo($"Error al eliminar zonificación: {ex.Message}");
        }
    }
}
