using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;

/// <summary>
/// Caso de uso para eliminar (soft delete) un documento
/// </summary>
public class EliminarDocumentoCasoDeUso
{
    private readonly IDocumentoRepositorio _repositorio;
    private readonly IServicioBlobStorage _servicioBlobStorage;
    private readonly ILogger<EliminarDocumentoCasoDeUso> _logger;

    public EliminarDocumentoCasoDeUso(
        IDocumentoRepositorio repositorio,
        IServicioBlobStorage servicioBlobStorage,
        ILogger<EliminarDocumentoCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _servicioBlobStorage = servicioBlobStorage ?? throw new ArgumentNullException(nameof(servicioBlobStorage));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la eliminación (soft delete) de un documento
    /// </summary>
    public async Task<Resultado<EliminarDocumentoResponse>> EjecutarAsync(
        EliminarDocumentoRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validar existencia primero (sin tracking)
            var documentoExistente = await _repositorio.ObtenerPorIdAsync(
                request.IdDocumentos,
                cancellationToken);

            if (documentoExistente == null)
            {
                return Resultado<EliminarDocumentoResponse>.Fallo(
                    $"No se encontró el documento con ID {request.IdDocumentos}");
            }

            if (!documentoExistente.Activo)
            {
                return Resultado<EliminarDocumentoResponse>.Fallo(
                    "El documento ya está inactivo");
            }

            try
            {
                await _servicioBlobStorage.MoverCertificadoDeDestinoAEliminadosSiCorrespondeAsync(
                    documentoExistente.Repositorio,
                    cancellationToken);
            }
            catch (InvalidOperationException ex)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning(ex, "No se pudo mover el archivo del documento a ELIMINADOS antes del soft delete");
                }

                return Resultado<EliminarDocumentoResponse>.Fallo(
                    $"No se pudo archivar el archivo en almacenamiento: {ex.Message}");
            }

            // Obtener con tracking para actualizar
            var documento = await _repositorio.ObtenerPorIdConTrackingAsync(
                request.IdDocumentos,
                cancellationToken);

            if (documento == null)
            {
                return Resultado<EliminarDocumentoResponse>.Fallo(
                    $"No se encontró el documento con ID {request.IdDocumentos}");
            }

            // Soft delete
            documento.MarcarEliminacion(usuarioAuditoria);

            // Guardar cambios (usando ActualizarAsync para soft delete)
            await _repositorio.ActualizarAsync(documento, cancellationToken);

            // Mapear a DTO
            var response = new EliminarDocumentoResponse(
                IdDocumentos: documento.IdDocumentos,
                FechaEliminacion: documento.FechaEliminacion ?? DateTime.UtcNow);

            return Resultado<EliminarDocumentoResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al eliminar documento: {Mensaje}", ex.Message);
            }
            return Resultado<EliminarDocumentoResponse>.Fallo(
                $"Error al eliminar documento: {ex.Message}");
        }
    }
}
