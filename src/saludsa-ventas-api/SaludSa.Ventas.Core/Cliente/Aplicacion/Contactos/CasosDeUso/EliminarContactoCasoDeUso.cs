using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos.CasosDeUso;

/// <summary>
/// Caso de uso para eliminar (soft delete) un contacto
/// </summary>
public class EliminarContactoCasoDeUso
{
    private readonly IContactoRepositorio _repositorio;
    private readonly ILogger<EliminarContactoCasoDeUso> _logger;

    public EliminarContactoCasoDeUso(
        IContactoRepositorio repositorio,
        ILogger<EliminarContactoCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la eliminación (soft delete) de un contacto
    /// </summary>
    public async Task<Resultado<EliminarContactoResponse>> EjecutarAsync(
        EliminarContactoRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validar existencia primero (sin tracking)
            var contactoExistente = await _repositorio.ObtenerPorIdAsync(
                request.IdContactos,
                cancellationToken);

            if (contactoExistente == null)
            {
                return Resultado<EliminarContactoResponse>.Fallo(
                    $"No se encontró el contacto con ID {request.IdContactos}");
            }

            if (!contactoExistente.Activo)
            {
                return Resultado<EliminarContactoResponse>.Fallo(
                    "El contacto ya está inactivo");
            }

            // Obtener con tracking para actualizar
            var contacto = await _repositorio.ObtenerPorIdConTrackingAsync(
                request.IdContactos,
                cancellationToken);

            if (contacto == null)
            {
                return Resultado<EliminarContactoResponse>.Fallo(
                    $"No se encontró el contacto con ID {request.IdContactos}");
            }

            // Soft delete usando método de dominio
            contacto.Eliminar(usuarioAuditoria);

            // Guardar cambios (usando ActualizarAsync para soft delete)
            await _repositorio.ActualizarAsync(contacto, cancellationToken);

            // Mapear a DTO
            var response = new EliminarContactoResponse(
                IdContactos: contacto.IdContactos,
                FechaEliminacion: contacto.FechaEliminacion!.Value);

            _logger.LogInformation(
                "Contacto eliminado exitosamente. IdContactos: {IdContactos}",
                contacto.IdContactos);

            return Resultado<EliminarContactoResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar contacto: {Mensaje}", ex.Message);
            return Resultado<EliminarContactoResponse>.Fallo(
                $"Error al eliminar contacto: {ex.Message}");
        }
    }
}
