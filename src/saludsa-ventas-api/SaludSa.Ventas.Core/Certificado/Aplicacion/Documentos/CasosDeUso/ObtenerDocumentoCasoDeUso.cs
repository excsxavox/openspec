using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;

/// <summary>
/// Caso de uso para obtener un documento por ID
/// </summary>
public class ObtenerDocumentoCasoDeUso
{
    private readonly IDocumentoRepositorio _repositorio;
    private readonly ILogger<ObtenerDocumentoCasoDeUso> _logger;

    public ObtenerDocumentoCasoDeUso(
        IDocumentoRepositorio repositorio,
        ILogger<ObtenerDocumentoCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la obtención de un documento por ID
    /// </summary>
    public async Task<Resultado<ObtenerDocumentoResponse>> EjecutarAsync(
        ObtenerDocumentoRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var documento = await _repositorio.ObtenerPorIdAsync(
                request.IdDocumentos,
                cancellationToken);

            if (documento == null)
            {
                return Resultado<ObtenerDocumentoResponse>.Fallo(
                    $"No se encontró el documento con ID {request.IdDocumentos}");
            }

            var documentoDto = new DocumentoDto(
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

            var response = new ObtenerDocumentoResponse(Documento: documentoDto);

            return Resultado<ObtenerDocumentoResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener documento: {Mensaje}", ex.Message);
            return Resultado<ObtenerDocumentoResponse>.Fallo(
                $"Error al obtener documento: {ex.Message}");
        }
    }
}
