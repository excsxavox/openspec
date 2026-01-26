using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;

/// <summary>
/// Caso de uso para actualizar un documento existente
/// </summary>
public class ActualizarDocumentoCasoDeUso
{
    private readonly IDocumentoRepositorio _repositorio;
    private readonly IActualizarNumeroCertificadoReportesServicio _actualizarNumeroCertificadoServicio;
    private readonly ILogger<ActualizarDocumentoCasoDeUso> _logger;

    public ActualizarDocumentoCasoDeUso(
        IDocumentoRepositorio repositorio,
        IActualizarNumeroCertificadoReportesServicio actualizarNumeroCertificadoServicio,
        ILogger<ActualizarDocumentoCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _actualizarNumeroCertificadoServicio = actualizarNumeroCertificadoServicio ?? throw new ArgumentNullException(nameof(actualizarNumeroCertificadoServicio));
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
            documentoParaActualizar.IdContratoAffinity = request.IdContratoAffinity;
            documentoParaActualizar.CodigoDigitalizacion = request.CodigoDigitalizacion;
            documentoParaActualizar.FechaModificacion = DateTime.UtcNow;
            documentoParaActualizar.UsuarioModificacion = usuarioAuditoria;

            // Guardar cambios
            var documentoActualizado = await _repositorio.ActualizarAsync(documentoParaActualizar, cancellationToken);

            // Actualizar número de certificado en tablas de reportes si se proporcionó
            if (!string.IsNullOrWhiteSpace(documentoActualizado.NumeroCertificado))
            {
                try
                {
                    await _actualizarNumeroCertificadoServicio.ActualizarNumeroCertificadoAsync(
                        documentoActualizado.IdVentas,
                        documentoActualizado.NumeroCertificado,
                        cancellationToken);
                }
                catch (Exception ex)
                {
                    // Log del error pero no fallar la actualización del documento
                    if (_logger.IsEnabled(LogLevel.Warning))
                    {
                        _logger.LogWarning(ex,
                            "No se pudo actualizar el número de certificado en tablas de reportes para venta {IdVentas}",
                            documentoActualizado.IdVentas);
                    }
                }
            }

            // Mapear a DTO completo para el frontend
            var documentoDto = new DocumentoDto(
                IdDocumentos: documentoActualizado.IdDocumentos,
                IdVentas: documentoActualizado.IdVentas,
                IdCatTipoDocumento: documentoActualizado.IdCatTipoDocumento,
                NumeroCertificado: documentoActualizado.NumeroCertificado,
                Repositorio: documentoActualizado.Repositorio,
                NombreArchivo: documentoActualizado.NombreArchivo,
                Extension: documentoActualizado.Extension,
                Tamanio: documentoActualizado.Tamanio,
                IdCatEstadoDocumento: documentoActualizado.IdCatEstadoDocumento,
                IdGeneradoPorUsuario: documentoActualizado.IdGeneradoPorUsuario,
                FechaGeneracion: documentoActualizado.FechaGeneracion,
                ReferenciaExterna: documentoActualizado.ReferenciaExterna,
                IdContratoAffinity: documentoActualizado.IdContratoAffinity,
                CodigoDigitalizacion: documentoActualizado.CodigoDigitalizacion,
                Activo: documentoActualizado.Activo,
                FechaCreacion: documentoActualizado.FechaCreacion,
                FechaModificacion: documentoActualizado.FechaModificacion,
                FechaEliminacion: documentoActualizado.FechaEliminacion,
                UsuarioCreacion: documentoActualizado.UsuarioCreacion,
                UsuarioModificacion: documentoActualizado.UsuarioModificacion,
                UsuarioEliminacion: documentoActualizado.UsuarioEliminacion);

            var response = new ActualizarDocumentoResponse(Documento: documentoDto);

            return Resultado<ActualizarDocumentoResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al actualizar documento: {Mensaje}", ex.Message);
            }
            return Resultado<ActualizarDocumentoResponse>.Fallo(
                $"Error al actualizar documento: {ex.Message}");
        }
    }
}
