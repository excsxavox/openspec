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
            var validacionResultado = ValidarRequest(request);
            if (validacionResultado != null)
            {
                return validacionResultado;
            }

            var urlRepositorioResultado = await ObtenerUrlRepositorioAsync(request, cancellationToken);
            if (urlRepositorioResultado.EsFallido)
            {
                return Resultado<CrearDocumentoResponse>.Fallo(urlRepositorioResultado.Error);
            }

            if (string.IsNullOrWhiteSpace(urlRepositorioResultado.Valor))
            {
                return Resultado<CrearDocumentoResponse>.Fallo("No se pudo obtener la URL del repositorio");
            }

            var validacionVentaResultado = await ValidarVentaAsync(request.IdVentas, cancellationToken);
            if (validacionVentaResultado != null)
            {
                return validacionVentaResultado;
            }

            var documento = CrearEntidadDocumento(request, urlRepositorioResultado.Valor, usuarioAuditoria);
            var documentoGuardado = await _repositorio.CrearAsync(documento, cancellationToken);

            await ActualizarNumeroCertificadoSiEsNecesarioAsync(documentoGuardado, cancellationToken);

            var documentoDto = MapearADocumentoDto(documentoGuardado);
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

    /// <summary>
    /// Valida los datos básicos del request
    /// </summary>
    private static Resultado<CrearDocumentoResponse>? ValidarRequest(CrearDocumentoRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.NombreArchivo))
        {
            return Resultado<CrearDocumentoResponse>.Fallo("El nombre del archivo es requerido");
        }

        if (request.Tamanio <= 0)
        {
            return Resultado<CrearDocumentoResponse>.Fallo("El tamaño del archivo debe ser mayor a cero");
        }

        return null;
    }

    /// <summary>
    /// Obtiene la URL del repositorio, subiendo el archivo si es necesario
    /// </summary>
    private async Task<Resultado<string>> ObtenerUrlRepositorioAsync(
        CrearDocumentoRequest request,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.Repositorio))
        {
            return Resultado<string>.Exito(request.Repositorio);
        }

        if (request.ContenidoArchivo == null || request.ContenidoArchivo.Length == 0)
        {
            return Resultado<string>.Fallo("El repositorio (URL) o el contenido del archivo es requerido");
        }

        var urlRepositorio = await _servicioBlobStorage.SubirCertificadoPdfAsync(
            request.ContenidoArchivo,
            request.NombreArchivo,
            cancellationToken);

        if (string.IsNullOrWhiteSpace(urlRepositorio))
        {
            return Resultado<string>.Fallo("No se pudo subir el archivo a blob storage");
        }

        return Resultado<string>.Exito(urlRepositorio);
    }

    /// <summary>
    /// Valida que la venta exista y esté activa
    /// </summary>
    private async Task<Resultado<CrearDocumentoResponse>?> ValidarVentaAsync(
        Guid idVentas,
        CancellationToken cancellationToken)
    {
        var venta = await _ventaRepositorio.ObtenerPorIdAsync(idVentas, cancellationToken);

        if (venta == null)
        {
            return Resultado<CrearDocumentoResponse>.Fallo($"No se encontró la venta con ID {idVentas}");
        }

        if (!venta.Activo)
        {
            return Resultado<CrearDocumentoResponse>.Fallo("La venta está inactiva");
        }

        return null;
    }

    /// <summary>
    /// Crea la entidad Documento desde el request
    /// </summary>
    private static Documento CrearEntidadDocumento(
        CrearDocumentoRequest request,
        string urlRepositorio,
        string usuarioAuditoria)
    {
        return new Documento
        {
            IdDocumentos = Guid.NewGuid(),
            IdVentas = request.IdVentas,
            IdCatTipoDocumento = request.IdCatTipoDocumento,
            NumeroCertificado = request.NumeroCertificado,
            Repositorio = urlRepositorio,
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
    }

    /// <summary>
    /// Actualiza el número de certificado en tablas de reportes si es necesario
    /// </summary>
    private async Task ActualizarNumeroCertificadoSiEsNecesarioAsync(
        Documento documentoGuardado,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(documentoGuardado.NumeroCertificado))
        {
            return;
        }

        try
        {
            await _actualizarNumeroCertificadoServicio.ActualizarNumeroCertificadoAsync(
                documentoGuardado.IdVentas,
                documentoGuardado.NumeroCertificado,
                cancellationToken);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex,
                    "No se pudo actualizar el número de certificado en tablas de reportes para venta {IdVentas}",
                    documentoGuardado.IdVentas);
            }
        }
    }

    /// <summary>
    /// Mapea la entidad Documento a DocumentoDto
    /// </summary>
    private static DocumentoDto MapearADocumentoDto(Documento documento)
    {
        return new DocumentoDto(
            IdDocumentos: documento.IdDocumentos,
            IdVentas: documento.IdVentas,
            IdCatTipoDocumento: documento.IdCatTipoDocumento,
            NumeroCertificado: documento.NumeroCertificado,
            Repositorio: documento.Repositorio,
            NombreArchivo: documento.NombreArchivo,
            Extension: documento.Extension,
            Tamanio: documento.Tamanio,
            IdCatEstadoDocumento: documento.IdCatEstadoDocumento,
            IdGeneradoPorUsuario: documento.IdGeneradoPorUsuario,
            FechaGeneracion: documento.FechaGeneracion,
            ReferenciaExterna: documento.ReferenciaExterna,
            IdContratoAffinity: documento.IdContratoAffinity,
            CodigoDigitalizacion: documento.CodigoDigitalizacion,
            Activo: documento.Activo,
            FechaCreacion: documento.FechaCreacion,
            FechaModificacion: documento.FechaModificacion,
            FechaEliminacion: documento.FechaEliminacion,
            UsuarioCreacion: documento.UsuarioCreacion,
            UsuarioModificacion: documento.UsuarioModificacion,
            UsuarioEliminacion: documento.UsuarioEliminacion);
    }
}
