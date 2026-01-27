using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;

/// <summary>
/// Caso de uso para crear un nuevo documento
/// </summary>
public class CrearDocumentoCasoDeUso
{
    private readonly IDocumentoRepositorio _repositorio;
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IActualizarNumeroCertificadoReportesServicio _actualizarNumeroCertificadoServicio;
    private readonly IServicioBlobStorage _servicioBlobStorage;
    private readonly ILogger<CrearDocumentoCasoDeUso> _logger;

    public CrearDocumentoCasoDeUso(
        IDocumentoRepositorio repositorio,
        IVentaRepositorio ventaRepositorio,
        IActualizarNumeroCertificadoReportesServicio actualizarNumeroCertificadoServicio,
        IServicioBlobStorage servicioBlobStorage,
        ILogger<CrearDocumentoCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _actualizarNumeroCertificadoServicio = actualizarNumeroCertificadoServicio ?? throw new ArgumentNullException(nameof(actualizarNumeroCertificadoServicio));
        _servicioBlobStorage = servicioBlobStorage ?? throw new ArgumentNullException(nameof(servicioBlobStorage));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la creación de un nuevo documento
    /// </summary>
    public async Task<Resultado<CrearDocumentoResponse>> EjecutarAsync(
        CrearDocumentoRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validaciones de negocio
            if (string.IsNullOrWhiteSpace(request.NombreArchivo))
            {
                return Resultado<CrearDocumentoResponse>.Fallo(
                    "El nombre del archivo es requerido");
            }

            if (request.Tamanio <= 0)
            {
                return Resultado<CrearDocumentoResponse>.Fallo(
                    "El tamaño del archivo debe ser mayor a cero");
            }

            // Si no se proporciona el repositorio (URL), significa que debemos subir el archivo primero
            string urlRepositorio = request.Repositorio ?? string.Empty;
            if (string.IsNullOrWhiteSpace(urlRepositorio) && request.ContenidoArchivo != null && request.ContenidoArchivo.Length > 0)
            {
                // Subir archivo a blob storage usando el servicio
                urlRepositorio = await _servicioBlobStorage.SubirCertificadoPdfAsync(
                    request.ContenidoArchivo,
                    request.NombreArchivo,
                    cancellationToken);

                if (string.IsNullOrWhiteSpace(urlRepositorio))
                {
                    return Resultado<CrearDocumentoResponse>.Fallo(
                        "No se pudo subir el archivo a blob storage");
                }
            }
            else if (string.IsNullOrWhiteSpace(urlRepositorio))
            {
                return Resultado<CrearDocumentoResponse>.Fallo(
                    "El repositorio (URL) o el contenido del archivo es requerido");
            }

            // Validar que la venta exista
            var venta = await _ventaRepositorio.ObtenerPorIdAsync(
                request.IdVentas,
                cancellationToken);

            if (venta == null)
            {
                return Resultado<CrearDocumentoResponse>.Fallo(
                    $"No se encontró la venta con ID {request.IdVentas}");
            }

            if (!venta.Activo)
            {
                return Resultado<CrearDocumentoResponse>.Fallo(
                    "La venta está inactiva");
            }

            // Crear entidad
            var documento = new Documento
            {
                IdDocumentos = Guid.NewGuid(),
                IdVentas = request.IdVentas,
                IdCatTipoDocumento = request.IdCatTipoDocumento,
                NumeroCertificado = request.NumeroCertificado,
                Repositorio = urlRepositorio, // Usar la URL obtenida de blob storage
                NombreArchivo = request.NombreArchivo,
                Extension = request.Extension,
                Tamanio = request.Tamanio,
                IdCatEstadoDocumento = request.IdCatEstadoDocumento,
                IdGeneradoPorUsuario = request.IdGeneradoPorUsuario,
                FechaGeneracion = request.FechaGeneracion,
                ReferenciaExterna = request.ReferenciaExterna,
                IdContratoAffinity = request.IdContratoAffinity,
                CodigoDigitalizacion = request.CodigoDigitalizacion,
                Activo = true,
                FechaCreacion = DateTime.UtcNow,
                UsuarioCreacion = usuarioAuditoria
            };

            // Guardar en repositorio
            var documentoGuardado = await _repositorio.CrearAsync(documento, cancellationToken);

            // Actualizar número de certificado en tablas de reportes si se proporcionó
            if (!string.IsNullOrWhiteSpace(documentoGuardado.NumeroCertificado))
            {
                try
                {
                    await _actualizarNumeroCertificadoServicio.ActualizarNumeroCertificadoAsync(
                        documentoGuardado.IdVentas,
                        documentoGuardado.NumeroCertificado,
                        cancellationToken);
                }
                catch (Exception ex)
                {
                    // Log del error pero no fallar la creación del documento
                    if (_logger.IsEnabled(LogLevel.Warning))
                    {
                        _logger.LogWarning(ex,
                            "No se pudo actualizar el número de certificado en tablas de reportes para venta {IdVentas}",
                            documentoGuardado.IdVentas);
                    }
                }
            }

            // Mapear a DTO completo para el frontend
            var documentoDto = new DocumentoDto(
                IdDocumentos: documentoGuardado.IdDocumentos,
                IdVentas: documentoGuardado.IdVentas,
                IdCatTipoDocumento: documentoGuardado.IdCatTipoDocumento,
                NumeroCertificado: documentoGuardado.NumeroCertificado,
                Repositorio: documentoGuardado.Repositorio,
                NombreArchivo: documentoGuardado.NombreArchivo,
                Extension: documentoGuardado.Extension,
                Tamanio: documentoGuardado.Tamanio,
                IdCatEstadoDocumento: documentoGuardado.IdCatEstadoDocumento,
                IdGeneradoPorUsuario: documentoGuardado.IdGeneradoPorUsuario,
                FechaGeneracion: documentoGuardado.FechaGeneracion,
                ReferenciaExterna: documentoGuardado.ReferenciaExterna,
                IdContratoAffinity: documentoGuardado.IdContratoAffinity,
                CodigoDigitalizacion: documentoGuardado.CodigoDigitalizacion,
                Activo: documentoGuardado.Activo,
                FechaCreacion: documentoGuardado.FechaCreacion,
                FechaModificacion: documentoGuardado.FechaModificacion,
                FechaEliminacion: documentoGuardado.FechaEliminacion,
                UsuarioCreacion: documentoGuardado.UsuarioCreacion,
                UsuarioModificacion: documentoGuardado.UsuarioModificacion,
                UsuarioEliminacion: documentoGuardado.UsuarioEliminacion);

            var response = new CrearDocumentoResponse(Documento: documentoDto);

            return Resultado<CrearDocumentoResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al crear documento: {Mensaje}", ex.Message);
            }
            return Resultado<CrearDocumentoResponse>.Fallo(
                $"Error al crear documento: {ex.Message}");
        }
    }
}
