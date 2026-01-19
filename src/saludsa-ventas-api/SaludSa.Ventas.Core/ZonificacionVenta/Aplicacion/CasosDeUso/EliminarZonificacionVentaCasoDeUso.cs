using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.Contratos;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para eliminar (lógicamente) una zonificación de venta
/// </summary>
public class EliminarZonificacionVentaCasoDeUso
{
    private readonly IZonificacionVentaRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public EliminarZonificacionVentaCasoDeUso(
        IZonificacionVentaRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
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
            var eliminado = await _repositorio.EliminarAsync(
                idZonificacionVenta,
                usuarioEliminacion,
                cancellationToken);

            if (!eliminado)
            {
                return Resultado<EliminarZonificacionVentaResponse>.Fallo(
                    $"No se encontró la zonificación de venta con ID {idZonificacionVenta}");
            }

            var response = new EliminarZonificacionVentaResponse(
                IdZonificacionVenta: idZonificacionVenta,
                Eliminado: true,
                Mensaje: "Zonificación de venta eliminada exitosamente");

            return Resultado<EliminarZonificacionVentaResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al eliminar zonificación de venta",
                ex,
                new Dictionary<string, string>
                {
                    { "IdZonificacionVenta", idZonificacionVenta.ToString() },
                    { "Mensaje", ex.Message }
                });
            return Resultado<EliminarZonificacionVentaResponse>.Fallo($"Error al eliminar zonificación: {ex.Message}");
        }
    }
}
