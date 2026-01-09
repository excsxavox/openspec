using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;

/// <summary>
/// Caso de uso para crear un nuevo documento
/// </summary>
public class CrearDocumentoCasoDeUso
{
    private readonly IDocumentoRepositorio _repositorio;
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly ILogger<CrearDocumentoCasoDeUso> _logger;

    public CrearDocumentoCasoDeUso(
        IDocumentoRepositorio repositorio,
        IVentaRepositorio ventaRepositorio,
        ILogger<CrearDocumentoCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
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
            if (string.IsNullOrWhiteSpace(request.NumeroCertificado))
            {
                return Resultado<CrearDocumentoResponse>.Fallo(
                    "El número de certificado es requerido");
            }

            if (string.IsNullOrWhiteSpace(request.Repositorio))
            {
                return Resultado<CrearDocumentoResponse>.Fallo(
                    "El repositorio es requerido");
            }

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
                Repositorio = request.Repositorio,
                NombreArchivo = request.NombreArchivo,
                Extension = request.Extension,
                Tamanio = request.Tamanio,
                IdCatEstadoDocumento = request.IdCatEstadoDocumento,
                IdGeneradoPorUsuario = request.IdGeneradoPorUsuario,
                FechaGeneracion = request.FechaGeneracion,
                ReferenciaExterna = request.ReferenciaExterna,
                Activo = true,
                FechaCreacion = DateTime.UtcNow,
                UsuarioCreacion = usuarioAuditoria
            };

            // Guardar en repositorio
            var documentoGuardado = await _repositorio.CrearAsync(documento, cancellationToken);

            // Mapear a DTO
            var response = new CrearDocumentoResponse(
                IdDocumentos: documentoGuardado.IdDocumentos,
                IdVentas: documentoGuardado.IdVentas,
                FechaCreacion: documentoGuardado.FechaCreacion);

            _logger.LogInformation(
                "Documento creado exitosamente. IdDocumentos: {IdDocumentos}, IdVentas: {IdVentas}",
                documentoGuardado.IdDocumentos,
                documentoGuardado.IdVentas);

            return Resultado<CrearDocumentoResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear documento: {Mensaje}", ex.Message);
            return Resultado<CrearDocumentoResponse>.Fallo(
                $"Error al crear documento: {ex.Message}");
        }
    }
}
