using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para eliminar (soft delete) una venta
/// </summary>
public class EliminarVentaCasoDeUso
{
    private readonly IVentaRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public EliminarVentaCasoDeUso(
        IVentaRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la eliminación (soft delete) de una venta
    /// </summary>
    public async Task<Resultado<EliminarVentaResponse>> EjecutarAsync(
        EliminarVentaRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validar existencia primero (sin tracking)
            var ventaExistente = await _repositorio.ObtenerPorIdAsync(
                request.IdVentas,
                cancellationToken);

            if (ventaExistente == null)
            {
                return Resultado<EliminarVentaResponse>.Fallo(
                    $"No se encontró la venta con ID {request.IdVentas}");
            }

            if (!ventaExistente.Activo)
            {
                return Resultado<EliminarVentaResponse>.Fallo(
                    "La venta ya está inactiva");
            }

            // Obtener con tracking para actualizar
            var venta = await _repositorio.ObtenerPorIdConTrackingAsync(
                request.IdVentas,
                cancellationToken);

            if (venta == null)
            {
                return Resultado<EliminarVentaResponse>.Fallo(
                    $"No se encontró la venta con ID {request.IdVentas}");
            }

            // Soft delete
            venta.Activo = false;
            venta.FechaEliminacion = DateTime.UtcNow;
            venta.UsuarioEliminacion = usuarioAuditoria;
            venta.FechaModificacion = DateTime.UtcNow;
            venta.UsuarioModificacion = usuarioAuditoria;

            // Guardar cambios (usando ActualizarAsync para soft delete)
            await _repositorio.ActualizarAsync(venta, cancellationToken);

            // Mapear a DTO
            var response = new EliminarVentaResponse(
                IdVentas: venta.IdVentas,
                FechaEliminacion: venta.FechaEliminacion ?? DateTime.UtcNow);

            return Resultado<EliminarVentaResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al eliminar venta",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            return Resultado<EliminarVentaResponse>.Fallo(
                $"Error al eliminar venta: {ex.Message}");
        }
    }
}
