using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Digitalizacion.Core.Aplicacion.Contratos;
using SaludSa.Digitalizacion.Core.Puertos.Salida;

namespace SaludSa.Digitalizacion.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para listar documentos de un registro
/// </summary>
public class ListarDocumentosCasoDeUso
{
    private readonly IDocumentoDigitalizacionRepositorio _documentoRepositorio;
    private readonly ILogger<ListarDocumentosCasoDeUso> _logger;

    public ListarDocumentosCasoDeUso(
        IDocumentoDigitalizacionRepositorio documentoRepositorio,
        ILogger<ListarDocumentosCasoDeUso> logger)
    {
        _documentoRepositorio = documentoRepositorio;
        _logger = logger;
    }

    public async Task<Resultado<ListarDocumentosRespuesta>> EjecutarAsync(
        Guid idRegistro,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var documentos = await _documentoRepositorio.ObtenerPorRegistroAsync(idRegistro, cancellationToken);

            var dtos = documentos
                .Where(d => d.Activo)
                .Select(d => new DocumentoDto(
                    d.IdDocumento,
                    d.NombreArchivo,
                    d.FechaCarga,
                    d.TamañoBytes,
                    d.Extension,
                    d.TipoMime
                ))
                .ToList();

            var respuesta = new ListarDocumentosRespuesta(dtos);

            return Resultado<ListarDocumentosRespuesta>.Exito(respuesta);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al listar documentos para registro {IdRegistro}", idRegistro);
            return Resultado<ListarDocumentosRespuesta>.Fallo("Error al listar documentos");
        }
    }
}
