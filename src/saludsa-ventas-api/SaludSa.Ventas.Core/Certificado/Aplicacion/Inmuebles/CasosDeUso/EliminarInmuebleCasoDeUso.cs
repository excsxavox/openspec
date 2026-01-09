using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles.CasosDeUso;

/// <summary>
/// Caso de uso para eliminar (soft delete) un inmueble
/// </summary>
public class EliminarInmuebleCasoDeUso
{
    private readonly IInmuebleRepositorio _repositorio;
    private readonly ILogger<EliminarInmuebleCasoDeUso> _logger;

    public EliminarInmuebleCasoDeUso(
        IInmuebleRepositorio repositorio,
        ILogger<EliminarInmuebleCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la eliminación (soft delete) de un inmueble
    /// </summary>
    public async Task<Resultado<EliminarInmuebleResponse>> EjecutarAsync(
        EliminarInmuebleRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validar existencia primero (sin tracking)
            var inmuebleExistente = await _repositorio.ObtenerPorIdAsync(
                request.IdInmuebles,
                cancellationToken);

            if (inmuebleExistente == null)
            {
                return Resultado<EliminarInmuebleResponse>.Fallo(
                    $"No se encontró el inmueble con ID {request.IdInmuebles}");
            }

            if (!inmuebleExistente.Activo)
            {
                return Resultado<EliminarInmuebleResponse>.Fallo(
                    "El inmueble ya está inactivo");
            }

            // Obtener con tracking para actualizar
            var inmueble = await _repositorio.ObtenerPorIdConTrackingAsync(
                request.IdInmuebles,
                cancellationToken);

            if (inmueble == null)
            {
                return Resultado<EliminarInmuebleResponse>.Fallo(
                    $"No se encontró el inmueble con ID {request.IdInmuebles}");
            }

            // Soft delete
            inmueble.Activo = false;
            inmueble.FechaEliminacion = DateTime.UtcNow;
            inmueble.UsuarioEliminacion = usuarioAuditoria;
            inmueble.FechaModificacion = DateTime.UtcNow;
            inmueble.UsuarioModificacion = usuarioAuditoria;

            // Guardar cambios (usando ActualizarAsync para soft delete)
            await _repositorio.ActualizarAsync(inmueble, cancellationToken);

            // Mapear a DTO
            var response = new EliminarInmuebleResponse(
                IdInmuebles: inmueble.IdInmuebles,
                FechaEliminacion: inmueble.FechaEliminacion!.Value);

            _logger.LogInformation(
                "Inmueble eliminado exitosamente. IdInmuebles: {IdInmuebles}",
                inmueble.IdInmuebles);

            return Resultado<EliminarInmuebleResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar inmueble: {Mensaje}", ex.Message);
            return Resultado<EliminarInmuebleResponse>.Fallo(
                $"Error al eliminar inmueble: {ex.Message}");
        }
    }
}
