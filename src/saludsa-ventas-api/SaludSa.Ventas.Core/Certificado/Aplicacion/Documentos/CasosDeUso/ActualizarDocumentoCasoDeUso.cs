using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;

/// <summary>
/// Caso de uso para actualizar un documento existente
/// </summary>
public class ActualizarDocumentoCasoDeUso
{
    private readonly IDocumentoRepositorio _repositorio;
    private readonly ILogger<ActualizarDocumentoCasoDeUso> _logger;

    public ActualizarDocumentoCasoDeUso(
        IDocumentoRepositorio repositorio,
        ILogger<ActualizarDocumentoCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la actualización de un documento
    /// </summary>
    public async Task<Resultado<ActualizarDocumentoResponse>> EjecutarAsync(
        ActualizarDocumentoRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validaciones
            if (string.IsNullOrWhiteSpace(request.NumeroCertificado))
            {
                return Resultado<ActualizarDocumentoResponse>.Fallo(
                    "El número de certificado es requerido");
            }

            if (request.Tamanio <= 0)
            {
                return Resultado<ActualizarDocumentoResponse>.Fallo(
                    "El tamaño del archivo debe ser mayor a cero");
            }

            // Validar existencia primero (sin tracking)
            var documentoExistente = await _repositorio.ObtenerPorIdAsync(
                request.IdDocumentos,
                cancellationToken);

            if (documentoExistente == null)
            {
                return Resultado<ActualizarDocumentoResponse>.Fallo(
                    $"No se encontró el documento con ID {request.IdDocumentos}");
            }

            // Obtener con tracking para actualizar
            var documentoParaActualizar = await _repositorio.ObtenerPorIdConTrackingAsync(
                request.IdDocumentos,
                cancellationToken);

            if (documentoParaActualizar == null)
            {
                return Resultado<ActualizarDocumentoResponse>.Fallo(
                    $"No se encontró el documento con ID {request.IdDocumentos}");
            }

            // Actualizar propiedades
            documentoParaActualizar.IdVentas = request.IdVentas;
            documentoParaActualizar.IdCatTipoDocumento = request.IdCatTipoDocumento;
            documentoParaActualizar.NumeroCertificado = request.NumeroCertificado;
            documentoParaActualizar.Repositorio = request.Repositorio;
            documentoParaActualizar.NombreArchivo = request.NombreArchivo;
            documentoParaActualizar.Extension = request.Extension;
            documentoParaActualizar.Tamanio = request.Tamanio;
            documentoParaActualizar.IdCatEstadoDocumento = request.IdCatEstadoDocumento;
            documentoParaActualizar.IdGeneradoPorUsuario = request.IdGeneradoPorUsuario;
            documentoParaActualizar.FechaGeneracion = request.FechaGeneracion;
            documentoParaActualizar.ReferenciaExterna = request.ReferenciaExterna;
            documentoParaActualizar.FechaModificacion = DateTime.UtcNow;
            documentoParaActualizar.UsuarioModificacion = usuarioAuditoria;

            // Guardar cambios
            var documentoActualizado = await _repositorio.ActualizarAsync(documentoParaActualizar, cancellationToken);

            // Mapear a DTO
            var response = new ActualizarDocumentoResponse(
                IdDocumentos: documentoActualizado.IdDocumentos,
                FechaModificacion: documentoActualizado.FechaModificacion!.Value);

            _logger.LogInformation(
                "Documento actualizado exitosamente. IdDocumentos: {IdDocumentos}",
                documentoActualizado.IdDocumentos);

            return Resultado<ActualizarDocumentoResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar documento: {Mensaje}", ex.Message);
            return Resultado<ActualizarDocumentoResponse>.Fallo(
                $"Error al actualizar documento: {ex.Message}");
        }
    }
}
