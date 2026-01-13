using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.Contratos;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para actualizar una zonificación de venta
/// </summary>
public class ActualizarZonificacionVentaCasoDeUso
{
    private readonly IZonificacionVentaRepositorio _repositorio;
    private readonly ILogger<ActualizarZonificacionVentaCasoDeUso> _logger;

    public ActualizarZonificacionVentaCasoDeUso(
        IZonificacionVentaRepositorio repositorio,
        ILogger<ActualizarZonificacionVentaCasoDeUso> logger)
    {
        _repositorio = repositorio;
        _logger = logger;
    }

    /// <summary>
    /// Actualiza una zonificación de venta existente (actualización parcial)
    /// </summary>
    public async Task<Resultado<ActualizarZonificacionVentaResponse>> EjecutarAsync(
        Guid idZonificacionVenta,
        ActualizarZonificacionVentaRequest request,
        string usuarioModificacion,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Actualizando zonificación de venta {IdZonificacionVenta}",
                idZonificacionVenta);

            var zonificacion = await _repositorio.ObtenerPorIdConTrackingAsync(
                idZonificacionVenta,
                cancellationToken);

            if (zonificacion == null)
            {
                _logger.LogWarning(
                    "Zonificación de venta {IdZonificacionVenta} no encontrada",
                    idZonificacionVenta);
                return Resultado<ActualizarZonificacionVentaResponse>.Fallo(
                    $"No se encontró la zonificación de venta con ID {idZonificacionVenta}");
            }

            // Actualización parcial: solo actualizar campos que vienen en el request
            if (request.IdLugar.HasValue)
                zonificacion.IdLugar = request.IdLugar.Value;

            if (request.IdUsuario.HasValue)
                zonificacion.IdUsuario = request.IdUsuario.Value;

            if (request.Activo.HasValue)
                zonificacion.Activo = request.Activo.Value;

            zonificacion.FechaModificacion = DateTime.UtcNow;
            zonificacion.UsuarioModificacion = usuarioModificacion;

            var resultado = await _repositorio.ActualizarAsync(zonificacion, cancellationToken);

            var response = new ActualizarZonificacionVentaResponse(
                IdZonificacionVenta: resultado.IdZonificacionVenta,
                IdLugar: resultado.IdLugar,
                IdUsuario: resultado.IdUsuario,
                Activo: resultado.Activo,
                FechaModificacion: resultado.FechaModificacion,
                Mensaje: "Zonificación de venta actualizada exitosamente");

            _logger.LogInformation(
                "Zonificación de venta {IdZonificacionVenta} actualizada exitosamente",
                idZonificacionVenta);

            return Resultado<ActualizarZonificacionVentaResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error al actualizar zonificación de venta {IdZonificacionVenta}: {Mensaje}",
                idZonificacionVenta,
                ex.Message);
            return Resultado<ActualizarZonificacionVentaResponse>.Fallo($"Error al actualizar zonificación: {ex.Message}");
        }
    }
}
